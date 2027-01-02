namespace SpartanGym.Domain.Common;

public readonly record struct PageRequest(int Number, int Size)
{
    // long: page = int.MaxValue no desborda
    public long Offset => (long)(Number - 1) * Size;
}
