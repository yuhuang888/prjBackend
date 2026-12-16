using System.Text.RegularExpressions;
using Google.GenAI.Types;
using Microsoft.Extensions.AI;

namespace prjBackend.Rag
{
    /// <summary>
    /// 小助手的完整流程：檢索 → 組提示詞 → 呼叫 Gemini（可呼叫 search_cars 工具）→ 整理引用來源。
    /// </summary>
    public class RagAnswerer
    {
        private const string BusyAnswer = "小助手目前忙碌中，請稍後再試。";

        private readonly RagSearcher _searcher;
        private readonly CarSearchTool _carTool;
        private readonly IChatClient _gemini;
        private readonly int _maxOutputTokens;
        private readonly string _thinkingLevel;
        private readonly ILogger<RagAnswerer> _logger;

        public RagAnswerer(RagSearcher searcher,
                           CarSearchTool carTool,
                           [FromKeyedServices("gemini")] IChatClient gemini,
                           IConfiguration config,
                           ILogger<RagAnswerer> logger)
        {
            _searcher = searcher;
            _carTool = carTool;
            _gemini = gemini;
            _maxOutputTokens = config.GetValue("Gemini:MaxOutputTokens", 1000);
            _thinkingLevel = config["Gemini:ThinkingLevel"] ?? "low";
            _logger = logger;
        }

        public async Task<RagAnswer> AskAsync(string question)
        {
            // 1. 檢索 FAQ／分店／論壇（Ollama 沒開、資料庫連不到時，不讓錯誤丟到前端）
            List<RagSearchHit> hits;
            AIFunction searchCars;
            try
            {
                hits = await _searcher.SearchAsync(question);
                searchCars = await _carTool.CreateAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "小助手檢索失敗");
                return new RagAnswer(BusyAnswer, new List<RagSource>());
            }

            // 2. 組提示詞（0 筆也要問 Gemini，因為它可能要呼叫 search_cars）
            var prompt = RagPromptBuilder.Build(question, hits);
            var messages = new List<ChatMessage>
            {
                new ChatMessage(ChatRole.System, prompt.System),
                new ChatMessage(ChatRole.User, prompt.User)
            };

            // 3. 車輛編號接在 RAG 來源後面
            _carTool.StartNumber = prompt.Sources.Count + 1;

            // 4. 呼叫 Gemini，把 search_cars 工具交給它
            var options = new ChatOptions
            {
                MaxOutputTokens = _maxOutputTokens,
                Tools = new List<AITool> { searchCars },
                RawRepresentationFactory = _ => new GenerateContentConfig
                {
                    ThinkingConfig = new ThinkingConfig
                    {
                        ThinkingLevel = ThinkingLevel.FromString(_thinkingLevel)
                    }
                }
            };
            string? answer = await CallGeminiAsync(messages, options);
            if (string.IsNullOrWhiteSpace(answer))
            {
                return new RagAnswer(BusyAnswer, new List<RagSource>());
            }

            // 5. 所有可引用的來源：RAG 段落在前，工具查到的車在後，編號連續
            var allSources = new List<RagSource>();
            for (int i = 0; i < prompt.Sources.Count; i++)
            {
                var h = prompt.Sources[i];
                allSources.Add(new RagSource(i + 1, h.Title, h.Url, h.SourceType));
            }
            for (int i = 0; i < _carTool.Found.Count; i++)
            {
                var car = _carTool.Found[i];
                string title = $"{car.Brand} {car.Model}（{car.ProductionYear}年，{CarSearchTool.FormatPrice(car.SellingPrice)}）";
                allSources.Add(new RagSource(_carTool.StartNumber + i, title, car.Url, "car"));
            }

            // 6. 找出回答裡引用的編號，對應回來源
            return new RagAnswer(answer, FindCitedSources(answer, allSources));
        }

        /// <summary>呼叫 Gemini。忙碌（5xx）時重試一次；失敗回傳 null，不讓例外丟出去。</summary>
        private async Task<string?> CallGeminiAsync(List<ChatMessage> messages, ChatOptions options)
        {
            for (int attempt = 1; attempt <= 2; attempt++)
            {
                try
                {
                    // 有工具時一次請求可能要來回兩趟 Gemini，所以給 30 秒
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                    var response = await _gemini.GetResponseAsync(messages, options, cts.Token);
                    return response.Text.Trim();
                }
                catch (Google.GenAI.ServerError ex) when (attempt == 1)
                {
                    _logger.LogWarning("Gemini 忙碌（{Status}），1 秒後重試", ex.StatusCode);
                    await Task.Delay(1000);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Gemini 呼叫失敗");
                    return null;
                }
            }
            return null;
        }

        private static List<RagSource> FindCitedSources(string answer, List<RagSource> sources)
        {
            var cited = new List<RagSource>();

            foreach (Match m in Regex.Matches(answer, @"\[(\d+)\]"))
            {
                int number = int.Parse(m.Groups[1].Value);

                // 編號超出範圍（模型亂寫）或重複的，跳過
                if (number < 1 || number > sources.Count || cited.Any(c => c.Number == number))
                {
                    continue;
                }

                cited.Add(sources[number - 1]);
            }

            return cited;
        }
    }

    /// <summary>小助手的回答，以及它引用的來源。</summary>
    public record RagAnswer(string Answer, List<RagSource> Sources);

    /// <summary>一個引用來源。Url 可能是 null（FAQ 沒有連結）。SourceType：faq / branch / forum / car。</summary>
    public record RagSource(int Number, string Title, string? Url, string SourceType);
}