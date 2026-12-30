namespace AiTools.Core.Services.Gemini;

public static class GeminiVoices
{
    /// <summary>
    /// 事前定義スタジオボイス（30種）
    /// </summary>
    public static readonly IReadOnlyList<GeminiVoiceItem> StudioVoices = new List<GeminiVoiceItem>
    {
        new() { Id = "Puck", DisplayName = "Puck", Gender = TtsVoiceGender.Male, Description = "元気の良い (スタジオボイス)" },
        new() { Id = "Charon", DisplayName = "Charon", Gender = TtsVoiceGender.Male, Description = "情報伝達に適した (スタジオボイス)" },
        new() { Id = "Kore", DisplayName = "Kore", Gender = TtsVoiceGender.Female, Description = "しっかりした (スタジオボイス)" },
        new() { Id = "Fenrir", DisplayName = "Fenrir", Gender = TtsVoiceGender.Male, Description = "興奮しやすい (スタジオボイス)" },
        new() { Id = "Aoede", DisplayName = "Aoede", Gender = TtsVoiceGender.Female, Description = "さわやかな (スタジオボイス)" },
        new() { Id = "Zephyr", DisplayName = "Zephyr", Gender = TtsVoiceGender.Female, Description = "明るい (スタジオボイス)" },
        new() { Id = "Leda", DisplayName = "Leda", Gender = TtsVoiceGender.Female, Description = "若々しい (スタジオボイス)" },
        new() { Id = "Orus", DisplayName = "Orus", Gender = TtsVoiceGender.Male, Description = "しっかりした (スタジオボイス)" },
        new() { Id = "Callirrhoe", DisplayName = "Callirrhoe", Gender = TtsVoiceGender.Female, Description = "気楽な (スタジオボイス)" },
        new() { Id = "Autonoe", DisplayName = "Autonoe", Gender = TtsVoiceGender.Female, Description = "明るい (スタジオボイス)" },
        new() { Id = "Enceladus", DisplayName = "Enceladus", Gender = TtsVoiceGender.Male, Description = "息っぽい (スタジオボイス)" },
        new() { Id = "Iapetus", DisplayName = "Iapetus", Gender = TtsVoiceGender.Male, Description = "クリアな (スタジオボイス)" },
        new() { Id = "Umbriel", DisplayName = "Umbriel", Gender = TtsVoiceGender.Male, Description = "気楽な (スタジオボイス)" },
        new() { Id = "Algieba", DisplayName = "Algieba", Gender = TtsVoiceGender.Male, Description = "なめらかな (スタジオボイス)" },
        new() { Id = "Despina", DisplayName = "Despina", Gender = TtsVoiceGender.Female, Description = "なめらかな (スタジオボイス)" },
        new() { Id = "Erinome", DisplayName = "Erinome", Gender = TtsVoiceGender.Female, Description = "クリアな (スタジオボイス)" },
        new() { Id = "Algenib", DisplayName = "Algenib", Gender = TtsVoiceGender.Male, Description = "しゃがれた (スタジオボイス)" },
        new() { Id = "Rasalgethi", DisplayName = "Rasalgethi", Gender = TtsVoiceGender.Male, Description = "情報伝達に適した (スタジオボイス)" },
        new() { Id = "Laomedeia", DisplayName = "Laomedeia", Gender = TtsVoiceGender.Female, Description = "元気の良い (スタジオボイス)" },
        new() { Id = "Achernar", DisplayName = "Achernar", Gender = TtsVoiceGender.Female, Description = "やわらかい (スタジオボイス)" },
        new() { Id = "Alnilam", DisplayName = "Alnilam", Gender = TtsVoiceGender.Male, Description = "しっかりした (スタジオボイス)" },
        new() { Id = "Schedar", DisplayName = "Schedar", Gender = TtsVoiceGender.Male, Description = "均一な (スタジオボイス)" },
        new() { Id = "Gacrux", DisplayName = "Gacrux", Gender = TtsVoiceGender.Female, Description = "成熟した (スタジオボイス)" },
        new() { Id = "Pulcherrima", DisplayName = "Pulcherrima", Gender = TtsVoiceGender.Female, Description = "はっきりした (スタジオボイス)" },
        new() { Id = "Achird", DisplayName = "Achird", Gender = TtsVoiceGender.Male, Description = "友好的な (スタジオボイス)" },
        new() { Id = "Zubenelgenubi", DisplayName = "Zubenelgenubi", Gender = TtsVoiceGender.Male, Description = "カジュアルな (スタジオボイス)" },
        new() { Id = "Vindemiatrix", DisplayName = "Vindemiatrix", Gender = TtsVoiceGender.Female, Description = "優しい (スタジオボイス)" },
        new() { Id = "Sadachbia", DisplayName = "Sadachbia", Gender = TtsVoiceGender.Male, Description = "活発な (スタジオボイス)" },
        new() { Id = "Sadaltager", DisplayName = "Sadaltager", Gender = TtsVoiceGender.Male, Description = "知識がある (スタジオボイス)" },
        new() { Id = "Sulafat", DisplayName = "Sulafat", Gender = TtsVoiceGender.Female, Description = "温かい (スタジオボイス)" }
    }.AsReadOnly();
}
