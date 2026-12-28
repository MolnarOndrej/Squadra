using System.Collections.Generic;

namespace Squadra.Campaign
{
    /// <summary>
    /// The folder the campaign's missions are found in: one on the disk in the game, one in memory in a test. Neither
    /// call throws for a folder or a file that cannot be read; it says why instead.
    /// </summary>
    public interface IMissionFolder
    {
        /// <summary>
        /// The names of the files in the folder itself, extension included, in any order. False, with the reason, when
        /// the folder is missing or cannot be read.
        /// </summary>
        bool TryList(out IReadOnlyList<string> fileNames, out string problem);

        /// <summary>The whole text of a file. False, with the reason, when it cannot be read.</summary>
        bool TryRead(string fileName, out string text, out string problem);
    }
}
