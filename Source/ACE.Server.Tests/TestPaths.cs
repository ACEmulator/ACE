using System;
using System.IO;

namespace ACE.Server.Tests
{
    internal static class TestPaths
    {
        /// <summary>
        /// The ACE.Server project folder, found by going up from the tests' output folder.<para />
        /// The output is bin/x64/Release/net10.0 when the solution builds it and bin/Release/net10.0 when the project is built alone,
        /// so the number of levels is not fixed.
        /// </summary>
        public static string ServerDirectory { get; } = FindServerDirectory();

        private static string FindServerDirectory()
        {
            for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
            {
                var candidate = Path.Combine(directory.FullName, "ACE.Server");

                if (File.Exists(Path.Combine(candidate, "ACE.Server.csproj")))
                    return candidate;
            }

            throw new DirectoryNotFoundException($"No ACE.Server folder that holds ACE.Server.csproj was found above {AppContext.BaseDirectory}");
        }
    }
}
