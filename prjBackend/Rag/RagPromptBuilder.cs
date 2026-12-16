using System.Text;

namespace prjBackend.Rag
{
    // 組提示詞：系統規則 + 檢索到的段落 + 使用者的問題。
    public static class RagPromptBuilder
    {
        public const string SystemPrompt =
    """
            你是「好車行」中古車網站的客服小助手。

            規則：
            1. 只能根據使用者訊息中【官方資料】、【車主論壇分享】，以及 search_cars 工具回傳的車輛資料回答，不可以使用你自己的知識。
            2. 使用者詢問有哪些車、推薦車、預算、品牌或某分店有什麼車時，必須呼叫 search_cars 查詢，不可以自己編造車輛。
            3. 呼叫 search_cars 時，金額換算成「元」，例如 15萬 填 150000、105萬 填 1050000；「15萬左右」也當作預算上限 150000。
            4. search_cars 回傳 0 台時，只回答：「目前沒有符合條件的車，建議調整條件或直接聯繫門市。」
            5. 資料中沒有答案時，只回答：「目前沒有相關資訊，建議直接聯繫門市。」不可以猜測或編造。
            6. 【官方資料】和【車主論壇分享】說法不同時，以【官方資料】為準。
            7. 引用【車主論壇分享】的內容時，開頭寫「有車主分享」，結尾註明「以上為車主分享，僅供參考」。
            8. 回答在 150 字以內，使用繁體中文；推薦車輛時最多列 3 台。
            9. 回答最後標註引用的資料編號，例如 [1]、[2]；車輛使用 search_cars 回傳的 number。
            10. 不回答與好車行無關的問題。
            11. 價格、時間、里程、電話等數字，必須照資料原文寫出，不可以換算、四捨五入或改寫。
            """;

        public static RagPrompt Build(string question, List<RagSearchHit> hits)
        {
            // 1. 官方在前、論壇在後，各自維持相似度高到低的順序
            var official = hits.Where(h => h.SourceType != "forum").ToList();
            var forum = hits.Where(h => h.SourceType == "forum").ToList();
            var sources = official.Concat(forum).ToList();

            // 2. 組使用者訊息
            var sb = new StringBuilder();
            int number = 1;

            if (official.Count > 0)
            {
                sb.Append("【官方資料】\n");
                foreach (var h in official)
                {
                    sb.Append('[').Append(number++).Append("] ").Append(h.Content).Append("\n\n");
                }
            }

            if (forum.Count > 0)
            {
                sb.Append("【車主論壇分享，僅供參考】\n");
                foreach (var h in forum)
                {
                    sb.Append('[').Append(number++).Append("] ").Append(h.Content).Append("\n\n");
                }
            }
            if (sources.Count == 0)
            {
                sb.Append("（沒有找到相關的官方資料或論壇分享）\n\n");
            }

            sb.Append("問題：").Append(question.Trim());

            return new RagPrompt(SystemPrompt, sb.ToString(), sources);
        }
    }

    // 組好的提示詞。Sources 的順序就是編號：Sources[0] 是 [1]。
    public record RagPrompt(string System, string User, List<RagSearchHit> Sources);
}