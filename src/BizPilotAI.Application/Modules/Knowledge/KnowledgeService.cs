using BizPilotAI.Application.Abstractions;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using BizPilotAI.Domain.Constants;
using BizPilotAI.Domain.Entities;
using BizPilotAI.Domain.Enums;
using BizPilotAI.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BizPilotAI.Application.Modules.Knowledge;

public sealed class KnowledgeService
{
    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IAiProvider _aiProvider;

    public KnowledgeService(IApplicationDbContext db, ITenantContext tenantContext, IAiProvider aiProvider)
    {
        _db = db;
        _tenantContext = tenantContext;
        _aiProvider = aiProvider;
    }

    public async Task<List<KnowledgeSourceDto>> GetSourcesAsync(CancellationToken ct = default)
    {
        var list = await _db.KnowledgeSources.OrderByDescending(k => k.CreatedAt).ToListAsync(ct);
        return list.Select(ToDto).ToList();
    }

    public async Task<KnowledgeSourceDto> IngestSourceAsync(CreateKnowledgeSourceRequest request, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.AiManage))
            throw new ForbiddenException();

        var sourceType = Enum.TryParse<KnowledgeSourceType>(request.SourceType, true, out var parsed)
            ? parsed
            : KnowledgeSourceType.Faq;

        var source = new KnowledgeSource
        {
            TenantId = _tenantContext.TenantId,
            Name = request.Name.Trim(),
            SourceType = sourceType,
            RawContent = request.Content,
            SourceUrl = request.SourceUrl,
            ProcessingStatus = KnowledgeProcessingStatus.Processing
        };
        _db.KnowledgeSources.Add(source);

        var chunks = SplitIntoChunks(request.Content, maxChars: 650, overlapChars: 80);
        foreach (var chunkText in chunks)
        {
            var embedding = await _aiProvider.CreateEmbeddingAsync(chunkText, ct);
            _db.KnowledgeChunks.Add(new KnowledgeChunk
            {
                TenantId = _tenantContext.TenantId,
                KnowledgeSourceId = source.Id,
                Content = chunkText,
                Embedding = embedding,
                MetadataJson = System.Text.Json.JsonSerializer.Serialize(new { source = source.Name })
            });
        }

        source.ChunkCount = chunks.Count;
        source.ProcessingStatus = KnowledgeProcessingStatus.Ready;
        await _db.SaveChangesAsync(ct);

        return ToDto(source);
    }

    public async Task DeleteSourceAsync(Guid sourceId, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.AiManage))
            throw new ForbiddenException();

        var source = await _db.KnowledgeSources.FirstOrDefaultAsync(k => k.Id == sourceId, ct)
            ?? throw new NotFoundException(nameof(KnowledgeSource), sourceId);

        _db.KnowledgeSources.Remove(source);
        await _db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Hybrid semantic (cosine similarity on embeddings) + keyword retrieval, strictly filtered by TenantId.
    /// </summary>
    public async Task<List<(string SourceName, string Content)>> RetrieveRelevantChunksAsync(string query, int topK = 4, CancellationToken ct = default)
    {
        var chunks = await _db.KnowledgeChunks
            .Include(c => c.KnowledgeSource)
            .Where(c => c.KnowledgeSource.ProcessingStatus == KnowledgeProcessingStatus.Ready)
            .ToListAsync(ct);

        if (chunks.Count == 0) return [];

        var queryEmbedding = await _aiProvider.CreateEmbeddingAsync(query, ct);
        var queryTerms = query.ToLowerInvariant()
            .Split([' ', ',', '.', '?', '!', '-', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length >= 2)
            .Distinct()
            .ToArray();

        var scored = chunks.Select(chunk =>
        {
            double score = 0;
            if (queryEmbedding is not null && chunk.Embedding is not null && queryEmbedding.Length == chunk.Embedding.Length)
            {
                score += CosineSimilarity(queryEmbedding, chunk.Embedding) * 3.0;
            }

            var lowerContent = chunk.Content.ToLowerInvariant();
            if (queryTerms.Length > 0)
            {
                var matches = queryTerms.Count(term => lowerContent.Contains(term, StringComparison.Ordinal));
                score += (double)matches / queryTerms.Length;
            }

            return (chunk, score);
        })
        .OrderByDescending(x => x.score)
        .Take(topK)
        .Select(x => (x.chunk.KnowledgeSource.Name, x.chunk.Content))
        .ToList();

        return scored;
    }

    private static List<string> SplitIntoChunks(string text, int maxChars, int overlapChars)
    {
        var result = new List<string>();
        var cleaned = text.Trim();
        if (string.IsNullOrEmpty(cleaned)) return result;

        var start = 0;
        while (start < cleaned.Length)
        {
            var len = Math.Min(maxChars, cleaned.Length - start);
            result.Add(cleaned.Substring(start, len).Trim());
            if (start + len >= cleaned.Length) break;
            start += Math.Max(1, len - overlapChars);
        }
        return result;
    }

    private static double CosineSimilarity(float[] a, float[] b)
    {
        double dot = 0, normA = 0, normB = 0;
        for (var i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            normA += a[i] * a[i];
            normB += b[i] * b[i];
        }
        var denom = Math.Sqrt(normA) * Math.Sqrt(normB);
        return denom == 0 ? 0 : dot / denom;
    }

    private static KnowledgeSourceDto ToDto(KnowledgeSource s) => new(
        s.Id, s.Name, s.SourceType.ToString(), s.ProcessingStatus.ToString(),
        s.ChunkCount, s.SourceUrl, s.CreatedAt);
}
