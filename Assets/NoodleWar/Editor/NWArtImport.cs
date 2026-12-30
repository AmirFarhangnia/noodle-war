using UnityEditor;
using System.Linq;
public class NWArtImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if(!assetPath.Contains("/NookoArt/")) return;
        var m=(ModelImporter)assetImporter;
        m.animationType=ModelImporterAnimationType.Legacy;
        m.importAnimation=true;
        var clips=m.defaultClipAnimations;
        if(clips.Length==0) clips=new[]{new ModelImporterClipAnimation{takeName="Take 001",name="Action",firstFrame=1,lastFrame=assetPath.EndsWith("Eat.fbx")?36:15}};
        var src=clips[0];
        if(assetPath.EndsWith("Classes.fbx"))
        {
            string[] names={"Idle","Run","Jump","KO"};
            int[] starts={1,65,89,123}, ends={61,85,119,151};
            m.clipAnimations=Enumerable.Range(0,4).Select(i=>new ModelImporterClipAnimation{
                name=names[i],takeName=src.takeName,firstFrame=starts[i],lastFrame=ends[i],
                wrapMode=i<2?UnityEngine.WrapMode.Loop:UnityEngine.WrapMode.Once
            }).ToArray();
        }
        else if(assetPath.EndsWith("Shoot.fbx") || assetPath.EndsWith("Eat.fbx"))
        {
            src.wrapMode=UnityEngine.WrapMode.Once;
            m.clipAnimations=new[]{src};
        }
    }
}

