using System;
using System.IO;
using UnityEditor;
using UnityEngine;
public static class ImportS3Package
{
    public static string Import()
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play first");
        foreach(var line in File.ReadAllLines("AgentScripts/S3PackageManifest.tsv"))
        {
            var parts=line.Split('|');var path=parts[1];var guid=parts[0];
            if(!path.StartsWith("Assets/S3_UnityVR"))throw new Exception("Unexpected package path: "+path);
            var existing=AssetDatabase.GUIDToAssetPath(guid);
            if(!string.IsNullOrEmpty(existing))throw new Exception("Existing GUID conflict: "+existing);
            if(File.Exists(path))throw new Exception("Existing asset path: "+path);
        }
        Directory.CreateDirectory("Temp/S3Import");
        File.Copy("E:/畢制測試資料/S3_UnityVR/S3_UnityVR.unitypackage.gz","Temp/S3Import/S3_UnityVR.unitypackage",true);
        AssetDatabase.ImportPackage("Temp/S3Import/S3_UnityVR.unitypackage",false);
        return "Imported 82 provided S3 assets through AssetDatabase; checked paths and GUIDs before import.";
    }
}
