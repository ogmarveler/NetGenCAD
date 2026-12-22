using System.Text;

namespace NetGenCAD.Core.Utility
{
    public static class FolderHierarchy
    {
        public static string GetHierarchy(string path)
        {
            var root = new DirectoryInfo(path);
            var result = new StringBuilder();
            result.AppendLine(root.FullName);
            AppendDirectory(result, root, string.Empty);
            return result.ToString();
        }

        private static void AppendDirectory(StringBuilder result, DirectoryInfo directory, string prefix)
        {
            var entries = directory.GetFileSystemInfos("*", new EnumerationOptions
            {
                AttributesToSkip = 0,
                IgnoreInaccessible = false
            })
                .OrderByDescending(entry => (entry.Attributes & FileAttributes.Directory) != 0)
                .ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(entry => entry.Name, StringComparer.Ordinal)
                .ToArray();

            for (var index = 0; index < entries.Length; index++)
            {
                var entry = entries[index];
                var isLast = index == entries.Length - 1;
                var isLink = (entry.Attributes & FileAttributes.ReparsePoint) != 0;
                result.Append(prefix).Append(isLast ? "\\-- " : "|-- ").Append(entry.Name);
                if (isLink)
                    result.Append(" [link]");
                result.AppendLine();

                if (!isLink && entry is DirectoryInfo child)
                    AppendDirectory(result, child, prefix + (isLast ? "    " : "|   "));
            }
        }
    }
}
