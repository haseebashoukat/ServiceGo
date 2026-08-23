using System.Collections.Generic;

namespace ServiceGo.Models
{
    public class ChatUserViewModel
    {
        public string ProviderId { get; set; }
        public string Name { get; set; }
        public string Img { get; set; }
    }

    public class MessageViewModel
    {
        public string Type { get; set; }
        public string Text { get; set; }
    }

    public class MessagesPageViewModel
    {
        public List<ChatUserViewModel> Chats { get; set; } = new List<ChatUserViewModel>();
        public List<MessageViewModel> ActiveMessages { get; set; } = new List<MessageViewModel>();
        public string ActiveProviderId { get; set; }
        public string ActiveProviderName { get; set; }
    }
}