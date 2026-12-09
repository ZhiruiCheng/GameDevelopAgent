using System.Text;

namespace Agent
{
    // static：工具不需要实例，直接 Tools.ReadFile(...) 调用
    internal static class Tools
    {
        const int MaxLines = 200;   // 一次最多返回多少行，防止一个大文件把上下文撑爆

        /// <summary>
        /// 读取 root 之内的一个文本文件，返回带行号的内容。
        /// 任何失败都返回以 "ERROR:" 开头的字符串，而不是抛异常，
        /// 因为这段文字是要发回给模型看的，模型看到 ERROR 才知道换路径或换做法。
        /// </summary>
        public static string ReadFile(string root, string path)
        {
            // ---- 1. 归一化根目录 ----
            // GetFullPath 把相对路径、..\、多余的斜杠全部折叠成规范的绝对路径。
            // TrimEnd 去掉末尾可能带的 '\'，保证后面拼分隔符时不会出现 "\\"。
            string rootFull = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar);

            // ---- 2. 拼出目标的绝对路径 ----
            // Path.Combine(root, path)：path 是相对路径时拼到 root 后面；
            //                           path 本身是绝对路径时直接返回 path（模型两种都可能填）。
            // 再 GetFullPath：把 path 里的 ..\ 折叠掉。
            //   例：root=C:\proj, path=..\..\Windows\win.ini → C:\Windows\win.ini
            //   折叠之后才能做下一步检查，否则字符串里带着 ..\ 看不出它跑出去了。
            string full;
            try
            {
                full = Path.GetFullPath(Path.Combine(rootFull, path));
            }
            catch (Exception e)   // 路径里有非法字符之类
            {
                return $"ERROR: 路径不合法: {path} ({e.Message})";
            }

            // ---- 3. 越界检查 ----
            // 必须以 "根目录 + 分隔符" 开头。加分隔符是为了排除 C:\proj2\... 这种前缀相同但不在目录内的情况。
            // OrdinalIgnoreCase：Windows 路径不分大小写。
            if (!full.StartsWith(rootFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                return $"ERROR: 路径越界，只能读取 {rootFull} 之内的文件: {full}";

            // ---- 4. 存在检查 ----
            // 错误信息里带上完整路径，模型才能对照自己填的 path 发现哪一段猜错了。
            if (!File.Exists(full))
                return $"ERROR: 文件不存在: {full}";

            // ---- 5. 读取并加行号 ----
            string[] lines;
            try
            {
                lines = File.ReadAllLines(full);
            }
            catch (Exception e)   // 没权限、被占用、不是文本等
            {
                return $"ERROR: 读取失败: {full} ({e.Message})";
            }

            var sb = new StringBuilder();
            sb.AppendLine($"文件: {full}（共 {lines.Length} 行）");   // 带上路径，模型就知道自己读过哪个文件
            int count = Math.Min(lines.Length, MaxLines);
            for (int i = 0; i < count; i++)
                sb.AppendLine($"{i + 1}: {lines[i]}");                // 行号从 1 开始，和编辑器一致

            if (lines.Length > MaxLines)
                sb.AppendLine($"...（已截断，只显示前 {MaxLines} 行，共 {lines.Length} 行）");

            return sb.ToString();
        }
    }
}
