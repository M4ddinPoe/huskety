using Huskety.App.Infrastructure.Import;
using Huskety.Contracts.Export;

namespace Huskety.App.Tests.Import;

public sealed class LocalImportMapperTests
{
    [Fact]
    public void ToTask_UhrzeitOhneTag_BehaeltDieUhrzeit()
    {
        var source = new ExportTask(
            Guid.NewGuid(), Guid.NewGuid(), "Titel", null, null, "09:00", null, false, null, 1, DateTime.UnixEpoch, DateTime.UnixEpoch);

        var task = LocalImportMapper.ToTask(source, DateTimeOffset.UnixEpoch);

        Assert.Null(task.DueDate.Value);
        Assert.Equal(new TimeOnly(9, 0), task.DueTime.Value);
    }
}
