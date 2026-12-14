using System.Security.Cryptography;
using System.Text;

namespace prjBackend.Rag
{
    public static class RagText
    {
        public static string Hash(string text)
        {
            //判斷內容是否有改變
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(text));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }

        public static string ToIdPart(string question)
        {
            //因為faq不會有id所以要自己建立id
            return string.Concat(question.Where(char.IsLetterOrDigit));
        }
    }
}
