using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using WackyTown.Driving;

namespace WackyTown.Game
{
    public enum BeamMode { Auto, On, Off }
    public enum DashSwitch { Lights, Horn, Special }

    // A click lasts one input frame. Keyboard and HUD actions arriving together count once.
    public sealed class DashboardControls
    {
        public BeamMode Lights { get; private set; }
        public float BeamPower => Lights==BeamMode.Auto ? 1 : Lights==BeamMode.On ? 2 : 0;
        int pending;
        public void Tap(DashSwitch which) => pending|=1<<(int)which;
        public void Clear() => pending=0;
        public void Reset() { Clear(); Lights=BeamMode.Auto; }
        public bool Collect(ref DriveKeys keys,bool enabled,bool driver,bool lightsKey)
        {
            int clicks=driver?pending:0;
            Clear();
            if(!enabled) return false;
            keys.Horn|=(clicks&2)!=0;
            keys.Ability|=(clicks&4)!=0;
            if(!lightsKey && (clicks&1)==0) return false;
            Lights=Lights==BeamMode.Auto ? BeamMode.On : Lights==BeamMode.On ? BeamMode.Off : BeamMode.Auto;
            return true;
        }
    }

    internal sealed class SwitchPanel
    {
        public readonly DashboardControls Input=new DashboardControls();
        readonly GameObject root;
        readonly Image[] plates=new Image[3];
        readonly Button[] buttons=new Button[3];
        readonly TMPro.TextMeshProUGUI[] captions=new TMPro.TextMeshProUGUI[3];
        readonly float[] until=new float[3];
        readonly float[] travel=new float[3];
        readonly Color dark=new Color(.06f,.082f,.14f,.97f);
        readonly Color active=new Color(1,.75f,.21f);
        float aspect;
        public SwitchPanel(Transform parent)
        {
            root=UiKit.MakeGroup(parent,"Cockpit switches");
            for(int i=0;i<3;i++)
            {
                var zone=UiKit.MakePanel(root.transform,((DashSwitch)i).ToString(),Color.clear,Vector2.zero,Vector2.zero,Vector2.zero);
                zone.raycastTarget=true;
                var button=buttons[i]=zone.gameObject.AddComponent<Button>();
                button.targetGraphic=zone;
                button.navigation=new Navigation { mode=Navigation.Mode.None };
                button.transition=Selectable.Transition.None;
                int n=i;
                button.onClick.AddListener(()=>Input.Tap((DashSwitch)n));
                var plate=plates[i]=UiKit.MakePanel(zone.transform,"Legend",dark,Vector2.zero,Vector2.zero,Vector2.zero);
                Fit(plate.rectTransform,.018f,.982f,.725f,.997f);
                UiKit.Round(plate,7);
                var text=captions[i]=UiKit.MakeText(plate.transform,"Label",Vector2.zero,Vector2.zero,Vector2.zero,
                    20,TMPro.TextAlignmentOptions.Center,Color.white);
                text.fontStyle=TMPro.FontStyles.Bold;
                text.textWrappingMode=TMPro.TextWrappingModes.NoWrap;
                text.enableAutoSizing=true;
                text.fontSizeMin=10;
                text.fontSizeMax=21;
                Fit(text.rectTransform,.034f,.966f,.04f,.96f);
            }
            root.SetActive(false);
        }
        static void Fit(RectTransform r,float left,float right,float low,float high)
        {
            r.anchorMin=new Vector2(left,low);
            r.anchorMax=new Vector2(right,high);
            r.offsetMin=r.offsetMax=Vector2.zero;
        }

        public void Reset()
        {
            Input.Reset();
            root.SetActive(false);
            for(int i=0;i<3;i++) until[i]=travel[i]=0;
        }

        public float Travel(int i) => travel[i];

        public void Update(ref DriveKeys keys,Car car,bool driver,bool playing)
        {
            bool visible=driver && playing && car!=null;
            if(root.activeSelf!=visible) root.SetActive(visible);
            bool change=Input.Collect(ref keys,playing && car!=null,visible,DriveInput.PressedThisFrame(KeyCode.L));
            if(!visible) return;
            float width=(float)Screen.width/Mathf.Max(1,Screen.height);
            if(width!=aspect)
            {
                aspect=width;
                // Match the screen projection of the right-hand bank at the 64 degree driver FOV.
                float scale=Mathf.Min(1,aspect*9/16)/(2*aspect*Mathf.Tan(32*Mathf.Deg2Rad)*8.83f);
                for(int i=0;i<3;i++)
                {
                    float x=.5f+(7.74f+.96f*(i-1))*scale;
                    Fit((RectTransform)buttons[i].transform,x-.48f*scale,x+.48f*scale,.028f,.211f);
                }
            }
            float now=Time.unscaledTime;
            if(change) until[0]=now+.24f;
            if(keys.Horn) until[1]=now+.35f;
            if(keys.Ability) until[2]=now+.25f;
            var a=car.Abil;
            bool live=a!=null && a.Active>0;
            string special=a?.Kind=="jump"?"Q JUMP":a?.Kind=="nitro"?"Q NITRO":a?.Kind=="shock"?"Q BLAST":"Q GRIP";
            for(int i=0;i<3;i++)
            {
                bool pressed=now<until[i] || (i==2 && live);
                float target=pressed?1:i==0 && Input.Lights==BeamMode.On?.6f:0;
                travel[i]=Mathf.MoveTowards(travel[i],target,Time.unscaledDeltaTime*16);
                var text=captions[i];
                string title=i==0?(Input.Lights==BeamMode.Auto?"L AUTO":Input.Lights==BeamMode.On?"L ON":"L OFF"):
                    i==1?"H HORN":special;
                if(text.text!=title) text.text=title;
                text.color=pressed?dark:i==2 && a!=null && a.Charge>=1?new Color(.51f,1,.83f):Color.white;
                var backing=plates[i];
                backing.color=pressed?active:dark;
            }
        }

        // Exercise the normal HUD raycast and button callback in the opt-in capture tour.
        internal void TestClick(int i)
        {
            var zone=(RectTransform)buttons[i].transform;
            var p=new PointerEventData(EventSystem.current) {
                position=RectTransformUtility.WorldToScreenPoint(null,zone.TransformPoint(zone.rect.center)) };
            var hits=new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(p,hits);
            if(hits.Count==0 || hits[0].gameObject!=zone.gameObject)
            {
                Debug.LogError("Dashboard test failed, blocked switch "+i);
                return;
            }
            ExecuteEvents.Execute(zone.gameObject,p,ExecuteEvents.pointerClickHandler);
        }
    }
}
