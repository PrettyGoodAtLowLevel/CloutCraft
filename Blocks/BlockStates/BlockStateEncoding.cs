namespace CloutCraft.Blocks.BlockStates
{
    //interface for decoding and encoding block property values into ushort metadata
    public interface IBlockProperty
    {
        //number of bits this property consumes in blockstate metadata
        int BitCount { get; }

        object Decode(ushort data);
        ushort Encode(ushort oldData, object value);
    }

    //generic property interface extends marker
    public interface IBlockProperty<T> : IBlockProperty
    {
        new T Decode(ushort data);
        ushort Encode(ushort oldData, T newValue);
    }

    //enum property, helps encode and decode enum values into a 16 bit short
    public class EnumProperty<T> : IBlockProperty<T> where T : Enum
    {
        private readonly int bitOffset;
        private readonly int bitCount; private readonly T[] values;
        public int BitCount => bitCount;

        public EnumProperty(int offset, int bitCount)
        {
            values = Enum.GetValues(typeof(T)) as T[] ?? throw new Exception("Enum type invalid.");
            bitOffset = offset; this.bitCount = bitCount;
        }

        public T Decode(ushort data)
        {
            int mask = (1 << bitCount) - 1;
            int index = (data >> bitOffset) & mask;
            if (index < 0 || index >= values.Length)
                index = 0; return values[index];
        }

        object IBlockProperty.Decode(ushort data) => Decode(data);
        public ushort Encode(ushort oldData, T newValue)
        {
            int mask = (1 << bitCount) - 1;
            int index = Array.IndexOf(values, newValue);
            if (index < 0 || index > mask) throw new Exception($"Invalid value {newValue} for property.");

            //clear the existing bits
            oldData = (ushort)(oldData & ~(mask << bitOffset));

            //set the new value
            return (ushort)(oldData | (index << bitOffset));
        }
        ushort IBlockProperty<T>.Encode(ushort oldData, T newValue) => Encode(oldData, newValue);

        //boxed encode for non-generic interface
        ushort IBlockProperty.Encode(ushort oldData, object value)
        {
            return Encode(oldData, (T)value);
        }
    }

    //bool property, helps encode true or false values into a 16 bit short
    public class BoolProperty : IBlockProperty<bool>
    {
        private readonly int bitOffset;
        private readonly int bitCount = 1;
        public int BitCount => bitCount;

        public BoolProperty(int offset)
        {
            bitOffset = offset;
        }

        public bool Decode(ushort data)
        {
            return ((data >> bitOffset) & 1) != 0;
        }

        object IBlockProperty.Decode(ushort data) => Decode(data);

        public ushort Encode(ushort oldData, bool newValue)
        {
            ushort cleared = (ushort)(oldData & ~(1 << bitOffset));
            return (ushort)(cleared | ((newValue ? 1 : 0) << bitOffset));
        }

        ushort IBlockProperty<bool>.Encode(ushort oldData, bool newValue) => Encode(oldData, newValue);
        ushort IBlockProperty.Encode(ushort oldData, object value) => Encode(oldData, (bool)value);
    }

    //byte property helps encode numbers 0-255 into a 16 bit short
    public class ByteProperty : IBlockProperty<byte>
    {
        private readonly int bitOffset;
        private readonly int bitCount = 8;
        public ByteProperty(int offset)
        {
            bitOffset = offset;
        }

        public int BitCount => bitCount;
        public byte Decode(ushort data)
        {
            return (byte)((data >> bitOffset) & 0xFF);
        }

        object IBlockProperty.Decode(ushort data) => Decode(data);
        public ushort Encode(ushort oldData, byte newValue)
        {
            ushort cleared = (ushort)(oldData & ~(0xFF << bitOffset));
            return (ushort)(cleared | (newValue << bitOffset));
        }

        ushort IBlockProperty<byte>.Encode(ushort oldData, byte newValue) => Encode(oldData, newValue);
        ushort IBlockProperty.Encode(ushort oldData, object value) => Encode(oldData, (byte)value);
    }
}