using BizPilotAI.Domain.Common;
using BizPilotAI.Domain.Enums;

namespace BizPilotAI.Domain.Entities;

public class AiAgent : TenantEntity
{
    public string Name { get; set; } = "Sales Assistant";
    public string SystemPrompt { get; set; } = string.Empty;
    public string Language { get; set; } = "Both"; // Bangla / English / Both
    public string Tone { get; set; } = "Friendly"; // Friendly / Professional
    public bool IsEnabled { get; set; } = true;
    public bool HumanHandoffEnabled { get; set; } = true;
    public decimal ConfidenceThreshold { get; set; } = 0.70m;
    public string WorkingHoursJson { get; set; } = "{}";

    public ICollection<AiAgentTool> Tools { get; set; } = new List<AiAgentTool>();
}

public class AiAgentTool : TenantEntity
{
    public Guid AiAgentId { get; set; }
    public string ToolCode { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public string ConfigurationJson { get; set; } = "{}";

    public AiAgent AiAgent { get; set; } = null!;
}

public class KnowledgeSource : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public KnowledgeSourceType SourceType { get; set; } = KnowledgeSourceType.Faq;
    public string? RawContent { get; set; }
    public string? FileUrl { get; set; }
    public string? SourceUrl { get; set; }
    public KnowledgeProcessingStatus ProcessingStatus { get; set; } = KnowledgeProcessingStatus.Pending;
    public int ChunkCount { get; set; }

    public ICollection<KnowledgeChunk> Chunks { get; set; } = new List<KnowledgeChunk>();
}

public class KnowledgeChunk : TenantEntity
{
    public Guid KnowledgeSourceId { get; set; }
    public string Content { get; set; } = string.Empty;
    public float[]? Embedding { get; set; }
    public string MetadataJson { get; set; } = "{}";

    public KnowledgeSource KnowledgeSource { get; set; } = null!;
}

public class AiUsageLog : TenantEntity
{
    public Guid? AiAgentId { get; set; }
    public Guid? ConversationId { get; set; }
    public string Provider { get; set; } = "AzureOpenAI";
    public string Model { get; set; } = "gpt-5-mini";
    public string Operation { get; set; } = "chat_reply";
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
    public decimal EstimatedCost { get; set; }
}

public class AiAgentMemory : TenantEntity
{
    public Guid ConversationId { get; set; }
    public string MemoryType { get; set; } = "summary";
    public string MemoryContent { get; set; } = string.Empty;
    public DateTimeOffset? ExpiresAt { get; set; }
}
