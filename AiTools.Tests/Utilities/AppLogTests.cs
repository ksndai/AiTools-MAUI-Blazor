namespace AiTools.Tests.Utilities;

public class AppLogTests
{
    [Theory]
    [InlineData(@"C:\Users\dev\repos\AiTools\AiTools\Platforms\Android\MainActivity.cs", "OnCreate", "MainActivity.OnCreate")]
    [InlineData("/home/runner/work/AiTools/Services/Workflow/AudioWorkflow.cs", "ExecuteAsync", "AudioWorkflow.ExecuteAsync")]
    [InlineData(@"C:\Users\dev\repos\AiTools\AiTools\Components\Pages\SettingsPage.razor.cs", "SaveSettings", "SettingsPage.SaveSettings")]
    [InlineData(@"C:\Users\dev\repos\AiTools\AiTools\Components\Pages\MainPage.razor", "OnInitializedAsync", "MainPage.OnInitializedAsync")]
    [InlineData(@"C:\Users\dev\repos\AiTools\AiTools\Services\Base\SharedComponentLogic.Dialogs.cs", "CopyToClipboardAsync", "SharedComponentLogic.CopyToClipboardAsync")]
    [InlineData("", "HandleError", "HandleError")]
    [InlineData("", "", "")]
    [InlineData(@"C:\Users\dev\repos\AiTools\AiTools\App.xaml.cs", "OnWindowActivated", "App.OnWindowActivated")]
    [InlineData(@"C:\Users\dev\repos\AiTools\AiTools\App.xaml.cs", "", "App")]
    public void FormatSource_ExtractsFileNameAndCaller_AcrossPathStyles(string filePath, string caller, string expected)
    {
        var actual = AppLog.FormatSource(filePath, caller);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("起動処理開始 (Android)", "MainActivity.OnCreate", "起動処理開始 (Android) - [MainActivity.OnCreate]")]
    [InlineData("HTTP要求: POST https://example.com\nヘッダー: {}\nボディ: {}", "LoggingHandler.SendAsync", "HTTP要求: POST https://example.com - [LoggingHandler.SendAsync]\nヘッダー: {}\nボディ: {}")]
    [InlineData("1行目\r\n2行目", "MyService.Run", "1行目 - [MyService.Run]\r\n2行目")]
    [InlineData("ソースなしメッセージ", "", "ソースなしメッセージ")]
    [InlineData("", "TestClass.Run", "[TestClass.Run]")]
    [InlineData("\n2行目", "TestClass.Run", "[TestClass.Run]\n2行目")]
    public void AppendSourceToFirstLine_InsertsSourceAtEndOfFirstLine(string message, string source, string expected)
    {
        var actual = AppLog.AppendSourceToFirstLine(message, source);

        Assert.Equal(expected, actual);
    }
}
