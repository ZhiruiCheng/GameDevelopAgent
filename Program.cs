using Anthropic;
using Anthropic.Models.Messages;
using System.Text.Json;
using Agent;
// 1. 自己读环境变量，显式交给 SDK。没设就立刻报你自己写的错，不用等 401
AnthropicClient client = new()
{
    ApiKey  = Environment.GetEnvironmentVariable("DEEPSEEK_API_KEY")
              ?? throw new Exception("没设 DEEPSEEK_API_KEY"),
    BaseUrl = "https://api.deepseek.com/anthropic",
};

//Tool定义

Tool readFile = new()
{
    Name = "Read_File",
    Description = "此工具用来读取文件的文本内容,当用户发送代码文件或者文本文件等可读成文本的文件时需调用此工具进行文本读取",
    InputSchema = new()
    {
        Properties = new Dictionary<string, JsonElement>
        {
            ["path"] = JsonSerializer.SerializeToElement(new { type = "string", description = "这里填写文件的路径名称" }),
        },
        Required = ["path"],
    },
};

// 2. 请求参数，就是笔记第 2 题那几个字段。没 System、没 Tools，所以是"最小"
var resp = await client.Messages.Create(new MessageCreateParams
{
    System = "你是代码分析助手。当前的根目录是C:\\UEProjects\\Wuwa\\Source\\Wuwa\\Public，WuwaUiManager.h在Public\\Game\\LGUI\\Core这个路径下",
    Tools = [readFile],    
    Model = "deepseek-flash",      // 用哪个模型，字符串
    MaxTokens = 1024,              // 输出上限
    Messages = [ new UserMessageParam("WuwaUiManager.h有多少行") ],   // 一条 role=user 的消息

});

// 3. 返回的 content 是块数组，不是一个字符串，因为以后会混着 tool_use 和 thinking 块
foreach (var block in resp.Content)
{
    if (block.TryPickThinking(out var th)) Console.WriteLine($"[thinking] {th.Thinking[..Math.Min(80, th.Thinking.Length)]}...");
    else if (block.TryPickText(out var text)) Console.WriteLine($"[text] {text.Text}");
    else if(block.TryPickToolUse(out var toolUse))
    {
        Console.WriteLine($"[tool_Use] {toolUse.Name}");
        toolUse.Input.TryGetValue("path", out var path);
        Console.WriteLine($"[tool_Use] {path.GetString()}");

    }
    else Console.WriteLine($"[other] {block}");
}

Console.WriteLine($"stop_reason={resp.StopReason} in={resp.Usage.InputTokens} out={resp.Usage.OutputTokens}");
