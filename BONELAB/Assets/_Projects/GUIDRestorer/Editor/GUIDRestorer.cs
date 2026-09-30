using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using System.IO;
using System;

namespace AMOAM
{
    public class GUIDRestorer : Editor
    {
        [MenuItem("AMOAM/GUID Restorer", priority = 0)]
        private void SaveGUIDs()
        {
            if (File.Exists("savedguids.txt")) return;

            File.Create("savedguids.txt");
        }

        private void SearchDirectory(string dir, Action<string> fileAction)
        {
            foreach (string filepath in Directory.GetFiles(dir)) fileAction.Invoke(filepath);
            foreach (string nextDir in Directory.GetDirectories(dir)) SearchDirectory(nextDir, fileAction);
        }
    }
}
