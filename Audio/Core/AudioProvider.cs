using OpenTK.Audio.OpenAL;
using OpenTK.Mathematics;

namespace CloutCraft.Audio.Core
{
    //allows us to use openAL's spatial audio system using .wav files
    public static class AudioProvider
    {
        private static readonly List<int> activeSources = new();

        //stores absolute world positions of 3D audio sources
        private static readonly Dictionary<int, Vector3d> spatialSources = new();

        //absolute world position of the listener
        private static Vector3d listenerPosition = Vector3d.Zero;

        public static float MasterVolume { get; set; } = 1.0f;
        public static AudioSpatialSettings SpatialSettings { get; set; }

        private static ALDevice device;
        private static ALContext context;
        private static bool initialized;

        //initialize
        public static void Initialize()
        {
            if (initialized) return;

            //open default audio device
            device = ALC.OpenDevice(null);

            if (device == ALDevice.Null)
                throw new Exception("Failed to open OpenAL audio device.");

            //create OpenAL context
            context = ALC.CreateContext(device, Array.Empty<int>());

            if (context == ALContext.Null)
            {
                ALC.CloseDevice(device);
                throw new Exception("Failed to create OpenAL context.");
            }

            //make context current
            if (!ALC.MakeContextCurrent(context))
            {
                ALC.DestroyContext(context);
                ALC.CloseDevice(device);

                throw new Exception("Failed to make OpenAL context current.");
            }

            //basic OpenAL settings
            AL.DistanceModel(ALDistanceModel.InverseDistance);
            initialized = true;

            //default listener
            SetListener(Vector3d.Zero, -Vector3.UnitZ, Vector3.UnitY);
        }

        //loading audio
        public static AudioClip LoadWav(string path)
        {
            EnsureInitialized();

            WavData wav = WavLoader.Load(path);

            int buffer = AL.GenBuffer();
            AL.BufferData(buffer, wav.Format, wav.Data, wav.SampleRate);

            ALError error = AL.GetError();

            if (error != ALError.NoError)
            {
                AL.DeleteBuffer(buffer);
                throw new Exception($"Failed to upload audio buffer '{path}': {error}");
            }

            float length = (float)wav.Data.Length / (wav.SampleRate * wav.BytesPerSample * wav.Channels);
            return new AudioClip(buffer, length);
        }

        //play sound
        public static AudioHandle Play(AudioClip clip, AudioMode mode = AudioMode.TwoD, Vector3d position = default, float volume = 1.0f, float pitch = 1.0f, bool loop = false)
        {
            EnsureInitialized();

            int source = AL.GenSource();

            AL.Source(source, ALSourcei.Buffer, clip.Buffer);
            AL.Source(source, ALSourcef.Gain, volume * MasterVolume);
            AL.Source(source, ALSourcef.Pitch, pitch);
            AL.Source(source, ALSourceb.Looping, loop);

            //source is relative to the listener
            if (mode == AudioMode.TwoD)
            {
                AL.Source(source, ALSourceb.SourceRelative, true);
                AL.Source(source, ALSource3f.Position, 0f, 0f, 0f);
            }
            //source uses world-space coordinates
            else
            {
                AL.Source(source, ALSourceb.SourceRelative, false);

                //store absolute position using double precision
                spatialSources[source] = position;

                //convert to listener-relative coordinates for OpenAL
                UpdateRelativeSourcePosition(source, position);

                //3D attenuation
                AL.Source(source, ALSourcef.ReferenceDistance, SpatialSettings.ReferenceDistance);
                AL.Source(source, ALSourcef.MaxDistance, SpatialSettings.MaxDistance);
                AL.Source(source, ALSourcef.RolloffFactor, SpatialSettings.RolloffFactor);
            }

            AL.SourcePlay(source);
            activeSources.Add(source);

            return new AudioHandle(source);
        }

        //stops a current audio from playing
        public static void StopSound(AudioHandle handle)
        {
            EnsureInitialized();
            AL.SourceStop(handle.Source);
        }

        //pauses a current audio
        public static void Pause(AudioHandle handle)
        {
            EnsureInitialized();
            AL.SourcePause(handle.Source);
        }

        //unpauses audio
        public static void Resume(AudioHandle handle)
        {
            EnsureInitialized();
            AL.SourcePlay(handle.Source);
        }

        //checks if a clip is currently playing
        public static bool IsPlaying(AudioHandle handle)
        {
            EnsureInitialized();

            AL.GetSource(handle.Source, ALGetSourcei.SourceState, out int state);
            return (ALSourceState)state == ALSourceState.Playing;
        }

        //sets source position using double-precision world coordinates
        public static void SetSourcePosition(AudioHandle handle, Vector3d position)
        {
            EnsureInitialized();

            //only 3D sources have world positions
            if (!spatialSources.ContainsKey(handle.Source))  return;

            //store absolute position
            spatialSources[handle.Source] = position;

            //update OpenAL position
            UpdateRelativeSourcePosition(handle.Source, position);
        }

        //sets source volume
        public static void SetSourceVolume(AudioHandle handle, float vol)
        {
            EnsureInitialized();
            AL.Source(handle.Source, ALSourcef.Gain, vol * MasterVolume);
        }

        //sets source pitch
        public static void SetSourcePitch(AudioHandle handle, float pitch)
        {
            EnsureInitialized();
            AL.Source(handle.Source, ALSourcef.Pitch, pitch);
        }

        //sets audio listener
        public static void SetListener(Vector3d position, Vector3 forward, Vector3 up)
        {
            EnsureInitialized();

            //store absolute listener position in double precision
            listenerPosition = position;

            //openAL listener always stays at the origin
            AL.Listener(ALListener3f.Position, 0f, 0f, 0f);

            //orientation
            float[] orientation = [ forward.X, forward.Y, forward.Z, up.X, up.Y, up.Z ];
            AL.Listener(ALListenerfv.Orientation, orientation);
        }

        //updates all audio
        public static void Update()
        {
            EnsureInitialized();

            for (int i = activeSources.Count - 1; i >= 0; i--)
            {
                int source = activeSources[i];
                AL.GetSource(source, ALGetSourcei.SourceState, out int state);

                //delete stopped sources
                if ((ALSourceState)state == ALSourceState.Stopped)
                {
                    AL.DeleteSource(source);

                    activeSources.RemoveAt(i);
                    spatialSources.Remove(source);

                    continue;
                }

                //update 3D source positions relative to the listener
                if (spatialSources.TryGetValue(source, out Vector3d worldPosition))
                {
                    UpdateRelativeSourcePosition(source, worldPosition);
                }
            }
        }

        //delete
        public static void Dispose()
        {
            if (!initialized) return;

            //delete all active sources
            foreach (int source in activeSources)
                AL.DeleteSource(source);

            activeSources.Clear();
            spatialSources.Clear();

            //release OpenAL context
            ALC.MakeContextCurrent(ALContext.Null);

            ALC.DestroyContext(context);
            ALC.CloseDevice(device);

            context = ALContext.Null;
            device = ALDevice.Null;

            listenerPosition = Vector3d.Zero;

            initialized = false;
        }

        //converts absolute world position into listener-relative position
        private static void UpdateRelativeSourcePosition(int source, Vector3d worldPosition)
        {
            //perform subtraction using double precision
            Vector3d relativePosition = worldPosition - listenerPosition;

            //convert only the relative position to floats for OpenAL
            AL.Source(source, ALSource3f.Position, (float)relativePosition.X, (float)relativePosition.Y, (float)relativePosition.Z);
        }

        //make sure audio engine is initalized
        private static void EnsureInitialized()
        {
            if (!initialized)
                throw new InvalidOperationException("AudioProvider has not been initialized.");
        }
    }
}