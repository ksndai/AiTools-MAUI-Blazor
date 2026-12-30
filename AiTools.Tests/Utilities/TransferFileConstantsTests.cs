namespace AiTools.Tests.Utilities;

public class TransferFileConstantsTests
{
    [Fact]
    public void GetSettingsExportFileName_GeneratesExpectedFileName()
    {
        var fileName = TransferFileConstants.GetSettingsExportFileName("20261229080000");

        Assert.Equal("AiTools_Settings_20261229080000.json", fileName);
    }

    [Fact]
    public void GetHistoryExportFileName_GeneratesExpectedFileName()
    {
        var fileName = TransferFileConstants.GetHistoryExportFileName("20261229080000");

        Assert.Equal("AiTools_History_20261229080000.zip", fileName);
    }

    [Fact]
    public void GetLogsExportFileName_GeneratesExpectedFileName()
    {
        var fileName = TransferFileConstants.GetLogsExportFileName("20261229080000");

        Assert.Equal("AiTools_Logs_20261229080000.zip", fileName);
    }

    [Fact]
    public void GetHistoryImportTempFileName_GeneratesExpectedFileName()
    {
        var id = Guid.Parse("11111111-2222-3333-4444-555555555555");
        var fileName = TransferFileConstants.GetHistoryImportTempFileName(id);

        Assert.Equal("import_11111111-2222-3333-4444-555555555555.zip", fileName);
    }
}
