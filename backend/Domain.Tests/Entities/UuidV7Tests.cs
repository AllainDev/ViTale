namespace Domain.Tests.Entities;

public class UuidV7Tests
{
    [Fact]
    public void CreateVersion7_ProducesTimeOrderedGuids()
    {
        var ids = new List<Guid>();
        for (int i = 0; i < 200; i++)
        {
            if (i > 0) Thread.Sleep(1); // đảm bảo mỗi GUID có timestamp ms riêng (TASK-15 fix)
            ids.Add(Guid.CreateVersion7());
        }

        // So sánh theo thứ tự byte big-endian (đúng cách PostgreSQL sắp xếp uuid)
        var sorted = ids
            .OrderBy(g => Convert.ToHexString(g.ToByteArray(bigEndian: true)), StringComparer.Ordinal)
            .ToList();

        Assert.Equal(ids, sorted);
    }

    [Fact]
    public void CreateVersion7_SetsVersionNibbleTo7()
    {
        var bytes = Guid.CreateVersion7().ToByteArray(bigEndian: true);
        Assert.Equal(0x70, bytes[6] & 0xF0);
    }

    [Fact]
    public void CreateVersion7_IsUnique()
    {
        var set = new HashSet<Guid>();
        for (int i = 0; i < 10_000; i++)
            Assert.True(set.Add(Guid.CreateVersion7()));
    }
}
