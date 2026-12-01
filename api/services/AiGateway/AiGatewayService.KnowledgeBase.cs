using api.Services.AiGateway.Dtos.Common;
using api.Services.AiGateway.Dtos.KnowledgeBase;

namespace api.Services.AiGateway;

public partial class AiGatewayService
{
    public async Task<GroupResponseDto> CreateGroupAsync(CreateGroupRequestDto request, CancellationToken cancellationToken = default)
    {
        using var client = await CreateClientAsync(cancellationToken);
        return await PostAsync<CreateGroupRequestDto, GroupResponseDto>(client, "KnowledgeBase/CreateGroup", request, cancellationToken);
    }

    public async Task<List<GroupResponseDto>> ListGroupsAsync(CancellationToken cancellationToken = default)
    {
        using var client = await CreateClientAsync(cancellationToken);
        return await GetAsync<List<GroupResponseDto>>(client, "KnowledgeBase/ListGroups", cancellationToken);
    }

    public async Task DeleteGroupAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var client = await CreateClientAsync(cancellationToken);
        await DeleteAsync(client, $"KnowledgeBase/DeleteGroup/{id}", cancellationToken);
    }

    public async Task<DocumentResponseDto> UploadDocumentAsync(UploadDocumentRequestDto request, CancellationToken cancellationToken = default)
    {
        using var client = await CreateClientAsync(cancellationToken);
        using var content = new MultipartFormDataContent();
        AddFormValue(content, "GroupId", request.GroupId.ToString());
        AddFilePart(content, "File", request.FileContent, request.FileName, request.ContentType);

        return await SendMultipartForJsonAsync<DocumentResponseDto>(client, "KnowledgeBase/UploadDocument", content, cancellationToken);
    }

    public async Task<List<DocumentResponseDto>> ListDocumentsAsync(Guid? groupId = null, CancellationToken cancellationToken = default)
    {
        using var client = await CreateClientAsync(cancellationToken);
        var endpoint = "KnowledgeBase/ListDocuments";
        if (groupId.HasValue)
        {
            endpoint += $"?GroupId={groupId.Value}";
        }

        return await GetAsync<List<DocumentResponseDto>>(client, endpoint, cancellationToken);
    }

    public async Task DeleteDocumentAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var client = await CreateClientAsync(cancellationToken);
        await DeleteAsync(client, $"KnowledgeBase/DeleteDocument/{id}", cancellationToken);
    }

    public async Task<FileResultDto> DownloadDocumentAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var client = await CreateClientAsync(cancellationToken);
        return await GetFileAsync(client, $"KnowledgeBase/DownloadDocument/{id}", cancellationToken);
    }

    public async Task<DocumentTextResponseDto> GetDocumentTextAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var client = await CreateClientAsync(cancellationToken);
        return await GetAsync<DocumentTextResponseDto>(client, $"KnowledgeBase/GetDocumentText/{id}", cancellationToken);
    }

    public async Task<DocumentMarkdownResponseDto> ExportDocumentMarkdownAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var client = await CreateClientAsync(cancellationToken);
        using var response = await SendAsync(client, new HttpRequestMessage(HttpMethod.Get, $"KnowledgeBase/ExportDocumentMarkdown/{id}"), cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        return new DocumentMarkdownResponseDto
        {
            Markdown = await response.Content.ReadAsStringAsync(cancellationToken),
            FileName = response.Content.Headers.ContentDisposition?.FileNameStar
                       ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"'),
            Source = response.Headers.TryGetValues("X-Markdown-Source", out var source) ? source.FirstOrDefault() : null,
            LlmProgress = response.Headers.TryGetValues("X-Markdown-Llm-Progress", out var progress) ? progress.FirstOrDefault() : null
        };
    }

    public async Task<List<ChunkMatchResponseDto>> SearchKnowledgeBaseAsync(SearchRequestDto request, CancellationToken cancellationToken = default)
    {
        using var client = await CreateClientAsync(cancellationToken);
        return await PostAsync<SearchRequestDto, List<ChunkMatchResponseDto>>(client, "KnowledgeBase/Search", request, cancellationToken);
    }

    public async Task<RagChatResponseDto> RagChatAsync(RagChatRequestDto request, CancellationToken cancellationToken = default)
    {
        using var client = await CreateClientAsync(cancellationToken);
        return await PostAsync<RagChatRequestDto, RagChatResponseDto>(client, "KnowledgeBase/RagChat", request, cancellationToken);
    }

    public async Task<AgentChatResponseDto> AgentChatAsync(AgentChatRequestDto request, CancellationToken cancellationToken = default)
    {
        using var client = await CreateClientAsync(cancellationToken);
        return await PostAsync<AgentChatRequestDto, AgentChatResponseDto>(client, "KnowledgeBase/AgentChat", request, cancellationToken);
    }
}
