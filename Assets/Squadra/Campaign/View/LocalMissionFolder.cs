using System;
using System.Collections.Generic;
using System.IO;
using System.Security;
using Squadra.Campaign;
using Squadra.MissionEditing;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// A missions folder on the local disk. The game's own is <c>StreamingAssets/Missions</c>, which Unity copies into a
    /// build as plain files, so a mission put there is found by a game that is already built. Files are read as the
    /// Mission Editor reads them. It needs a platform whose streaming assets are real files, as on the desktop; on
    /// Android and the web they are not.
    /// </summary>
    sealed class LocalMissionFolder : IMissionFolder
    {
        readonly LocalMissionFiles files = new LocalMissionFiles();

        LocalMissionFolder(string location)
        {
            Location = location;
        }

        /// <summary>The folder the game's missions are in.</summary>
        public static LocalMissionFolder OfTheGame => new LocalMissionFolder(Application.streamingAssetsPath + "/Missions");

        public string Location { get; }

        public bool TryList(out IReadOnlyList<string> fileNames, out string problem)
        {
            fileNames = null;
            problem = null;
            try
            {
                string[] names = Directory.GetFiles(Location);
                for (int i = 0; i < names.Length; i++) names[i] = Path.GetFileName(names[i]);
                fileNames = names;
                return true;
            }
            catch (Exception reason) when (reason is IOException || reason is UnauthorizedAccessException || reason is SecurityException)
            {
                problem = reason.Message;
                return false;
            }
        }

        public bool TryRead(string fileName, out string text, out string problem)
        {
            MissionFileContent content = files.Read(Path.Combine(Location, fileName));
            text = content.Text;
            problem = content.Error;
            return content.Status == MissionFileStatus.Ok;
        }
    }
}
