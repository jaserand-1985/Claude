using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WackyTown.Game
{
    // Overrides stay separate from the saved quality selector. Choosing a quality
    // tier resets the five overrides, leaving the independent frame counter alone.
    public static class ScenicGraphics
    {
        const string Prefix="wt.scenic.";
        static readonly string[] keys={"scale","samples","shadows","occlusion","bloom","fps"};
        static readonly string[] labels={"Render scale","Anti-aliasing","Shadows","Ambient shade","Bloom","FPS counter"};
        static readonly string[][] choices={
            new[]{"70%","85%","100%","115%"},new[]{"Off","2x","4x"},
            new[]{"Off","197 ft","394 ft","591 ft"},new[]{"Off","On"},new[]{"Off","On"},new[]{"Off","On"}};
        static readonly int[][] presets={ new[]{0,0,1,0,0,0}, new[]{1,1,2,0,1,0}, new[]{2,2,3,1,1,0} };
        public static string ActiveTier { get; private set; }
        public static bool Counter {get; private set;}
        public static string Device => SystemInfo.graphicsDeviceName;
        public static string Resolve(string setting,int mb,string device)
        {
            if(setting!="auto") return setting;
            if(device.IndexOf("RTX 2060 SUPER",StringComparison.OrdinalIgnoreCase)>=0) return "high";
            return mb>0 && mb<3000 ? "low" : mb>=6000 ? "high" : "medium";
        }
        public static string Tier => Resolve(GameSettings.Get(GameSettings.Quality),SystemInfo.graphicsMemorySize,Device);
        static int Pick(int i,string tier,bool defaults)
        {
            int preset=presets[tier=="high"?2:tier=="medium"?1:0][i];
            return defaults?preset:Mathf.Clamp(PlayerPrefs.GetInt(Prefix+keys[i],preset),0,choices[i].Length-1);
        }
        public static void ResetOverrides()
        {
            for(int i=0;i<5;i++) PlayerPrefs.DeleteKey(Prefix+keys[i]);
        }
        internal static MenuView.SettingLine[] Options()
        {
            var lines=new MenuView.SettingLine[keys.Length];
            for(int i=0;i<lines.Length;i++)
                lines[i]=new MenuView.SettingLine{ Key=keys[i], Label=labels[i], Choices=choices[i],
                    Names=choices[i],Current=choices[i][Pick(i,Tier,false)] };
            return lines;
        }
        public static void Save(string key,string value)
        {
            int i=Array.IndexOf(keys,key);
            if(i<0) return;
            int option=Array.IndexOf(choices[i],value);
            if(option<0) return;
            PlayerPrefs.SetInt(Prefix+key,option);
            Apply();
        }
        public static void Apply(string preview=null)
        {
            // Never dirty a project asset in the editor.
            if(Application.isEditor || !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)) return;
            string tier=preview??Tier;
            ActiveTier=tier;
            int Index(int i) => Pick(i,tier,preview!=null);
            pipeline.renderScale=new[]{.7f,.85f,1f,1.15f}[Index(0)];
            pipeline.msaaSampleCount=1<<Index(1);
            pipeline.shadowDistance=60*Index(2);
            bool shade=false,glow=false;
            foreach(var f in Resources.FindObjectsOfTypeAll<ScriptableRendererFeature>())
                if(f.GetType().Name=="ScreenSpaceAmbientOcclusion")
                {
                    f.SetActive(Index(3)>0);
                    shade=f.isActive;
                }
            foreach(var v in UnityEngine.Object.FindObjectsByType<Volume>())
                if(v.isGlobal && v.sharedProfile!=null && v.profile.TryGet(out Bloom bloom))
                {
                    bloom.active=Index(4)>0;
                    glow=bloom.active;
                }
            Counter=Index(5)>0;
            Debug.Log($"[Scenic] {Device} {tier} scale={pipeline.renderScale:F2} samples={pipeline.msaaSampleCount} shadows={pipeline.shadowDistance} AO={shade} bloom={glow}");
        }
    }
}
