using System.Net;
using Chat.Client.DTOs;
using Chat.Client.Repositories.Contract;
using Microsoft.AspNetCore.Components;

namespace Chat.Client.Pages.Chats;

public abstract class SeeChatBase : ComponentBase
{
    [Inject]
    protected IChatIntegration? ChatIntegration { get; set; }
    [Inject]
    protected NavigationManager? NavigationManager { get; set; }
    [Parameter]
    public Guid ToUserId { get; set; }

    protected ChatDto? ChatDto { get; set; }
    protected string? Text { get; set; } = string.Empty;
    protected List<MessageDto>? MessageDtos { get; set; } = new ();

    protected override async Task OnInitializedAsync()
    {
       var loaded = await LoadChatInfo(ToUserId);
       if (!loaded || ChatDto is null || ChatDto.Id == Guid.Empty)
           return;

       await LoadMessagesOfChat(ChatDto.Id);
    }

    private async Task<bool> LoadChatInfo(Guid toUserId)
    {
        var (statusCode, response) = await ChatIntegration!.GetUserChats(toUserId);
        if (statusCode == HttpStatusCode.Unauthorized)
        {
            NavigationManager!.NavigateTo("api/users/login");
            return false;
        }
        if (statusCode != HttpStatusCode.OK)
        {
            return false;
        }
        ChatDto = response as ChatDto;
        return ChatDto is not null;
    }

    private async Task LoadMessagesOfChat(Guid chatId)
    {
        var (statusCode, response) = await ChatIntegration!.GetMessagesOfChat(chatId);
        if (statusCode == HttpStatusCode.Unauthorized)
        {
            NavigationManager?.NavigateTo("api/users/login");
        }
        else if (statusCode != HttpStatusCode.OK)
        {
            
        }
        MessageDtos = response as List<MessageDto> ?? new List<MessageDto>();
    }

    protected async Task SendMessage()
    {
        if (string.IsNullOrWhiteSpace(Text) || ChatDto is null)
            return;

        var (statusCode, response) = await ChatIntegration!.SendTextMessage(ChatDto!.Id, Text!);
        if (statusCode == HttpStatusCode.Unauthorized)
        {
            NavigationManager?.NavigateTo("api/users/login");
        }
        else if (statusCode != HttpStatusCode.OK)
        {
            
        }
        else if (response is MessageDto message)
        {
            MessageDtos!.Add(message);
            Text = string.Empty;
        }
    }
}