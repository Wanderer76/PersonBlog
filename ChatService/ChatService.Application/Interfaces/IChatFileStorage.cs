using ChatService.Domain.Entities;
using Infrastructure.Models;
using Infrastructure.Services;
using Shared.Models;
using Shared.Services;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChatService.Application.Interfaces;

public interface IChatFileStorage
{
    Task<MessageFile> PutFileAsync(Guid chatId, Guid messageId, FileMetadataModel file, CancellationToken cancellationToken = default);
    Task RemoveFileAsync(Guid chatId, string objectName, CancellationToken cancellationToken = default);
}

internal class ChatFileStorage(IGuidManager guidManager, IDateTimeManager dateTimeManager, IFileStorageFactory fileStorageFactory)
    : IChatFileStorage
{
    public async Task<MessageFile> PutFileAsync(Guid chatId, Guid messageId, FileMetadataModel file, CancellationToken cancellationToken = default)
    {
        using var storage = fileStorageFactory.CreateFileStorage();
        var now = dateTimeManager.UtcNow();
        var objectName = await storage.PutFileAsync(chatId, $"{messageId}:{now}:{file.Name}", file.ContentStream, cancellationToken);

        return new MessageFile
        {
            Id = guidManager.GetNewGuid(),
            ContentType = file.ContentType,
            CreatedAt = now,
            FileExtension = file.FileExtension,
            Length = file.Length,
            MessageId = messageId,
            Name = file.Name,
            ObjectName = objectName
        };
    }

    public async Task RemoveFileAsync(Guid chatId, string objectName, CancellationToken cancellationToken = default)
    {
        using var storage = fileStorageFactory.CreateFileStorage();
        await storage.RemoveFileAsync(chatId, objectName, cancellationToken);
    }
}