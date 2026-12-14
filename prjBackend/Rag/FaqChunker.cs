using System.Text;

namespace prjBackend.Rag
{
    public static class FaqChunker
    {
        public static List<RagChunk> ChunkFolder(string folderPath)
        {
            var chunks = new List<RagChunk>();

            foreach(string path in Directory.GetFiles(folderPath, "*.md").Order(StringComparer.Ordinal))
            {
                string fileName = Path.GetFileName(path);
                string text = File.ReadAllText(path);
                chunks.AddRange(ChunkFile(fileName, text));
            }
            return chunks;
        }

        public static List<RagChunk> ChunkFile(string fileName, string text)
        {
            var chunks = new List<RagChunk>();
            string topic = Path.GetFileNameWithoutExtension(fileName);

            string? question = null;

            var ans = new StringBuilder();

            //對應faq格式做處理
            foreach(string raw in text.Split('\n'))
            {
                string line = raw.TrimEnd('\r');//去掉避免wimdows跟docker環境不同

                if (line.StartsWith("## "))//遇到新問題 先儲存上一段
                {
                    SaveCurrent(chunks, fileName, topic, question, ans);
                    question = line[3..].Trim();
                    ans.Clear();
                }
                else if(line.StartsWith("# "))
                {
                    SaveCurrent(chunks, fileName, topic, question, ans);
                    topic = line[2..].Trim();
                    question = null;
                    ans.Clear();
                }
                else if (question is not null)           // 一般文字加ans
                {
                    ans.AppendLine(line).Append('\n');
                }
            }
            SaveCurrent(chunks, fileName, topic, question, ans); //檔案結束儲存最後一遍
            return chunks;
        }

        private static void SaveCurrent(List<RagChunk> chunks, string fileName, string topic, string? question, StringBuilder answer)
        {
            if (question is null) return;            // 還沒開始任何一段
            string body = answer.ToString().Trim();
            if (body.Length == 0) return;            // 只有標題、沒有內容 → 跳過

            string title = $"{topic}｜{question}";
            string content = $"{title}\n{body}";

            chunks.Add(new RagChunk
            {
                Id = $"faq:{fileName}#{RagText.ToIdPart(question)}",
                SourceType = "faq",
                SourceId = fileName,
                Title = title,
                Content = content,
                ContentHash = RagText.Hash(content)
            });
        }

    }
}
