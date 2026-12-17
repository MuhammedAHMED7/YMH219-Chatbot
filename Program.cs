using YMH219.Chatbot.UI;

namespace YMH219.Chatbot;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
