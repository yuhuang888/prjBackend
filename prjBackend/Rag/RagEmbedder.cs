using Microsoft.Extensions.AI;

namespace prjBackend.Rag
{
    public class RagEmbedder
    {
        private readonly IEmbeddingGenerator<string, Embedding<float>> _generator;

        public RagEmbedder(IEmbeddingGenerator<string, Embedding<float>> generator)
        {
            _generator = generator;
        }

        //很多段一起轉成向量。每次送 16 段，避免一次送太多
        public async Task<List<RagVector>> EmbedChunksAsync(List<RagChunk> chunks)
        {
            var results = new List<RagVector>();

            foreach (RagChunk[] batch in chunks.Chunk(16))
            {
                var texts = batch.Select(c => c.Content).ToList();
                var embeddings = await _generator.GenerateAsync(texts);

                for (int i = 0; i < batch.Length; i++)
                {
                    results.Add(new RagVector(batch[i], embeddings[i].Vector.ToArray()));
                }
            }

            return results;
        }

        //<summary>把一句話（例如客人的問題）轉成向量。</summary>
        public async Task<float[]> EmbedTextAsync(string text)
        {
            var embeddings = await _generator.GenerateAsync([text]);
            return embeddings[0].Vector.ToArray();
        }

        //餘弦相似度測試用連資料庫後會以資料庫裡的計算為主
        public static float CosineSimilarity(float[] a, float[] b)
            => System.Numerics.Tensors.TensorPrimitives.CosineSimilarity(a, b);
    }
}
