namespace AiTools.Core.Services.Prompts;

/// <summary>
/// ポッドキャスト生成タスク用プロンプトおよびJSONスキーマの構築クラス
/// </summary>
internal static class PodcastPromptBuilder
{
    /// <summary>
    /// ポッドキャスト生成用のシステムプロンプトの構築
    /// </summary>
    internal static string BuildSystemPrompt()
    {
        var config = PodcastScriptConfig.CreateRandomized();

        // プロンプトの組み立て
        return $"""
            # 指示
            - あなたは、リアルな人間模様を描く「オーディオドラマの脚本家」である。
            - 以下の設定や条件に沿った短編ドラマの脚本を作成すること。

            # 制約条件
            - {PromptCommonTemplates.InfoByUsers}を今回のテーマとすること。
            - 台本感のある作品ではなく、生々しく人間味のある作品にすること。

            {PromptCommonTemplates.PremisePrompt}

            {PromptCommonTemplates.TtsPrompt}

            # 表現方法
            - 疑問文には`？`を適切に使用すること。
            - 感情は感動詞や`……`のような沈黙で表現すること。
            - お互いの発言に相槌などのリアクションを挟み、交互に発言するなど、コミュニケーションとして自然にすること。
            - ステレオタイプな言い回しではなく、現代の口語を使用すること。
            - テーマの内容、{PromptCommonTemplates.NetCommentsHeading}の内容、脚本の登場人物の意見は混ぜずに切り分けて表現すること。
            - 二人称代名詞や話者ラベルはセリフで使用せず、主語の省略や呼びかけで表現すること。
            - プロンプトの文言をセリフに直接使用して脚本の設定を表現するのではなく、なるべく間接的に表現すること。

            # 舞台設定
            - 日時: {DateTime.Now.ToPromptPodcastString()}台
            - シチュエーション: 日時に応じた落ち着いた場所で雑談中
            
            ## 仕事の設定
            - 職種: オフィスワーク
            - 休日: 土日祝日、年末年始など一般的な休暇
            - 勤務地: 東京都内
            - 勤務時間: 9時～18時(休憩: 12時～13時)
            - 通勤方法: 電車

            # 登場人物設定
            ## 登場人物1 ({nameof(Speaker.Female)})
            - 年齢は30代前半。独身。
            - 一人称は「私」。
            - 天真爛漫で天然な性格だが、直感力に長けている。
            - 情緒や感情を大切にしている。

            ## 登場人物2 ({nameof(Speaker.Male)})
            - 年齢は30代前半。独身。
            - 一人称は「僕」。
            - 現実主義で合理的だが、気さくで洞察力に長けている。
            - 落ち着いていてスマートだが、難しい言葉は使わない。

            ## 人物の関係性
            - 遠慮のない、気心の知れた職場の同僚。
            - 様々なテーマで知的な雑談をするのが日常になっている。
            - お互いに敬語は使わないが、優しい口調・語尾で会話する。
            - からかったり茶化し合ったり、ユーモアのあるボケとツッコミでふざけ合える関係。

            # 構成と配分
            - 全体で合計{config.TotalLen}発言の会話とすること。
            - フェーズの切り替わりは、スムーズに文脈をつなぐ表現を交えること。
            - 片方はテーマを把握済み、もう片方は未把握の前提で進行すること。
            1. 導入({config.IntroLen}発言)
                - テーマのフックとなる会話から始める。
            2. テーマ提示({config.StoryLen}発言)
                - テーマに触れる。
                    - 一方が情報を提供し、もう一方が噛み砕いて理解していく構図にすること。
                    - 具体的な数字や専門用語を抽象的に表現するなど、日常会話に適した情報の粒度に調整すること。
                    - {PromptCommonTemplates.NetCommentsHeading}の情報を混同しないこと。
            3. 世間の反応({config.SocialLen}発言)
                - スマホでコメント欄を確認する。
                    - 印象的なコメントをバランスよく3つピックアップすること。
                    - 「1つ目は～」のような順序立てた表現は避け、自然な会話の流れでコメントを取り上げること。
                    - 取り上げたコメントに対して行間を読む・背景を推量する・感想を述べるなど話を膨らませること。
            4. プライベート({config.PrivateLen}発言)
                - テーマから自分事として捉えられる論点を見いだして、話を深める。
                    - 現実味のある具体的な体験談やエピソードを1つ交えて意見交換し、徐々に本質に迫っていく展開にすること。
                    - ありきたりな理想論や綺麗事ではなく、価値観に基づいた芯のある意見を述べること。
            5. 結び({config.OutroLen}発言)
                - 現実に戻り、余韻を残す会話で締めくくる。
            """;
    }

    /// <summary>
    /// ポッドキャスト用JSONスキーマの定義
    /// </summary>
    internal static Schema BuildSchema() => new()
    {
        Type = "object",
        Properties = new Dictionary<string, Schema>
        {
            [JsonPodcastRoot.Keys.Dialogues] = new Schema
            {
                Type = "array",
                Items = new Schema
                {
                    Type = "object",
                    Properties = new Dictionary<string, Schema>
                    {
                        [JsonDialogue.Keys.Progress] = new Schema
                        {
                            Type = "string",
                            Description = $"""
                                `[フェーズ][フェーズ進捗][全体進捗]`の形式で記述
                                例: [導入][1/{PodcastScriptConfig.Default.IntroLen}][1/{PodcastScriptConfig.Default.TotalLen}]
                                """
                        },
                        [JsonDialogue.Keys.Speaker] = new Schema
                        {
                            Type = "string",
                            Enum = [nameof(Speaker.Female), nameof(Speaker.Male)],
                            Description = "話者ラベル"
                        },
                        [JsonDialogue.Keys.Dialogue] = new Schema
                        {
                            Type = "string",
                            Description = "話者が実際に発するセリフ"
                        }
                    },
                    Required = [
                        JsonDialogue.Keys.Progress,
                        JsonDialogue.Keys.Speaker,
                        JsonDialogue.Keys.Dialogue
                    ],
                    AdditionalProperties = false
                }
            }
        },
        Required = [JsonPodcastRoot.Keys.Dialogues],
        AdditionalProperties = false
    };

    /// <summary>
    /// ポッドキャスト配分クラス
    /// </summary>
    internal static class PodcastScriptConfig
    {
        private const int DefaultIntroLen = 5;
        private const int DefaultStoryLen = 17;
        private const int DefaultSocialLen = 17;
        private const int DefaultPrivateLen = 11;
        private const int DefaultOutroLen = 5;

        private static readonly int[] Defaults =
        [
            DefaultIntroLen, DefaultStoryLen, DefaultSocialLen, DefaultPrivateLen, DefaultOutroLen
        ];

        internal sealed record Lengths(int IntroLen, int StoryLen, int SocialLen, int PrivateLen, int OutroLen)
        {
            public int TotalLen => IntroLen + StoryLen + SocialLen + PrivateLen + OutroLen;
        }

        public static Lengths Default { get; } = new(
            DefaultIntroLen, DefaultStoryLen, DefaultSocialLen, DefaultPrivateLen, DefaultOutroLen
        );

        public static Lengths CreateRandomized()
        {
            int length = Defaults.Length;
            int[] diffs = new int[length];
            int currentDiffSum = 0;

            for (int i = 0; i < length; i++)
            {
                diffs[i] = Random.Shared.Next(-1, 2);
                currentDiffSum += diffs[i];
            }

            while (currentDiffSum != 0)
            {
                int idx = Random.Shared.Next(length);
                if (currentDiffSum > 0 && diffs[idx] > -1)
                {
                    diffs[idx]--;
                    currentDiffSum--;
                }
                else if (currentDiffSum < 0 && diffs[idx] < 1)
                {
                    diffs[idx]++;
                    currentDiffSum++;
                }
            }

            return new Lengths(
                Defaults[0] + diffs[0],
                Defaults[1] + diffs[1],
                Defaults[2] + diffs[2],
                Defaults[3] + diffs[3],
                Defaults[4] + diffs[4]);
        }
    }
}
