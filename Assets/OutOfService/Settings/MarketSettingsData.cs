using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace OutOfService
{
    public enum MarketAction { Forward, Backward, Left, Right, Sprint, Jump, Interact, Flashlight, Hands, TorchSlot, Inspect, Restart, Crouch, UseItem }

    [Serializable]
    public struct MarketBinding
    {
        public Key key;
        public int mouse;
        public MarketBinding(Key value){key=value;mouse=-1;}
        public static MarketBinding Mouse(int button)=>new(){key=Key.None,mouse=button};
        public bool Valid=>mouse>=0?mouse<=4:key!=Key.None&&key!=Key.Escape&&Enum.IsDefined(typeof(Key),key);
        public bool Same(MarketBinding other)=>mouse==other.mouse&&(mouse>=0||key==other.key);
        public ButtonControl Control {
            get {
                // Bindings are validated when loading/applying, not in the per-frame input path.
                if(mouse<0)return Keyboard.current!=null&&key!=Key.None?Keyboard.current[key]:null;
                var m=UnityEngine.InputSystem.Mouse.current;if(m==null)return null;
                return mouse switch{0=>m.leftButton,1=>m.rightButton,2=>m.middleButton,3=>m.backButton,4=>m.forwardButton,_=>null};
            }
        }
        public string Display=>mouse>=0?new[]{"마우스 왼쪽","마우스 오른쪽","마우스 가운데","마우스 뒤로","마우스 앞으로"}[Mathf.Clamp(mouse,0,4)]:key switch {
            Key.LeftShift=>"왼쪽 Shift",Key.RightShift=>"오른쪽 Shift",Key.LeftCtrl=>"왼쪽 Ctrl",Key.RightCtrl=>"오른쪽 Ctrl",Key.LeftAlt=>"왼쪽 Alt",Key.RightAlt=>"오른쪽 Alt",Key.Space=>"Space",Key.Digit1=>"1",Key.Digit2=>"2",_=>Control?.displayName??key.ToString() };
    }

    [Serializable]
    public sealed class MarketSettingsData
    {
        public int version=1,width=1920,height=1080,displayMode=0,frameLimit=120,shadowQuality=2,textureQuality=0,antialiasing=2;
        /// <summary>언어: -1 PC 언어를 따름, 0 한국어, 1 English (Loc)</summary>
        public int language=-1;
        /// <summary>난이도: 0 쉬움, 1 보통, 2 어려움 (Difficulty)</summary>
        public int difficulty=1;
        public bool vSync,invertY,pauseOnFocusLoss=true;
        /// <summary>잡힘 연출·아줌마 추격 때의 화면 흔들림 (걸을 때 흔들림은 CameraMotion.screenShake 가 따로 정한다)</summary>
        public bool cameraShake=true;
        /// <summary>화면 밝기: 1 이 원래 밝기. 어두운 곳을 주로 밝힌다</summary>
        public float brightness=1;
        public float renderScale=1,fieldOfView=75,sensitivity=1,masterVolume=1,ambienceVolume=1;
        public MarketBinding[] bindings=DefaultBindings();
        public static MarketBinding[] DefaultBindings()=>new[]{new MarketBinding(Key.W),new(Key.S),new(Key.A),new(Key.D),new(Key.LeftShift),new(Key.Space),new(Key.E),new(Key.F),new(Key.Digit1),new(Key.Digit2),MarketBinding.Mouse(1),new(Key.R),new(Key.LeftCtrl),new(Key.Q)};
        public MarketSettingsData Copy()=>JsonUtility.FromJson<MarketSettingsData>(JsonUtility.ToJson(this));
        public void Validate()
        {
            version=1;width=Mathf.Clamp(width,960,7680);height=Mathf.Clamp(height,540,4320);displayMode=Mathf.Clamp(displayMode,0,2);
            frameLimit=Array.IndexOf(new[]{0,60,90,120,144,165,240},frameLimit)>=0?frameLimit:120;
            language=Mathf.Clamp(language,-1,1);difficulty=Mathf.Clamp(difficulty,0,2);shadowQuality=Mathf.Clamp(shadowQuality,0,2);textureQuality=Mathf.Clamp(textureQuality,0,2);antialiasing=Mathf.Clamp(antialiasing,0,2);
            float Safe(float value,float fallback,float min,float max)=>float.IsNaN(value)||float.IsInfinity(value)?fallback:Mathf.Clamp(value,min,max);
            renderScale=Safe(renderScale,1,.70f,1.20f);brightness=Safe(brightness,1,.5f,2);fieldOfView=Safe(fieldOfView,75,60,100);sensitivity=Safe(sensitivity,1,.10f,3);
            masterVolume=Safe(masterVolume,1,0,1);ambienceVolume=Safe(ambienceVolume,1,0,1);
            var defaults=DefaultBindings();
            // 예전 저장(동작 수가 적던 때)은 버리지 않고, 새로 생긴 동작만 기본 키로 채운다
            if(bindings!=null&&bindings.Length>0&&bindings.Length<defaults.Length){var grown=DefaultBindings();Array.Copy(bindings,grown,bindings.Length);bindings=grown;}
            bool invalid=bindings==null||bindings.Length!=defaults.Length;
            if(!invalid)for(int i=0;i<bindings.Length;i++){
                if(!bindings[i].Valid){invalid=true;break;}
                for(int j=0;j<i;j++)if(bindings[i].Same(bindings[j]))invalid=true;
            }
            if(invalid)bindings=defaults;
        }
        public bool SameDisplay(MarketSettingsData other)=>width==other.width&&height==other.height&&displayMode==other.displayMode;
    }

    public static class MarketSettingsStore
    {
        public static MarketSettingsData Load(string path,out string warning)
        {
            warning="";if(!File.Exists(path))return new MarketSettingsData();
            try {
                var data=JsonUtility.FromJson<MarketSettingsData>(File.ReadAllText(path));
                if(data==null||data.version!=1)throw new InvalidDataException("Unsupported settings version");
                data.Validate();return data;
            }catch(Exception error)when(error is IOException||error is ArgumentException||error is UnauthorizedAccessException){
                warning="설정 파일을 읽지 못해 기본값을 불러왔습니다. 적용하면 새로 저장됩니다.";return new MarketSettingsData();
            }
        }
        public static bool Save(string path,MarketSettingsData data,out string error)
        {
            error="";
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string temporary=path+".tmp";File.WriteAllText(temporary,JsonUtility.ToJson(data,true));
                if(File.Exists(path))File.Replace(temporary,path,path+".bak");else File.Move(temporary,path);
                return true;
            }catch(Exception e)when(e is IOException||e is UnauthorizedAccessException||e is ArgumentException){error="설정을 저장하지 못했습니다. 변경 전 상태로 돌아갑니다.";return false;}
        }
    }

    public static class MarketControls
    {
        static readonly MarketSettingsData defaults=new();
        static MarketSettingsData Data=>MarketSettings.Instance?MarketSettings.Instance.Current:defaults;
        public static bool Held(MarketAction action)=>!MarketSettings.InputBlocked&&((Data.bindings[(int)action].Control?.isPressed??false)||PadHeld(action));
        public static bool Pressed(MarketAction action)=>!MarketSettings.InputBlocked&&((Data.bindings[(int)action].Control?.wasPressedThisFrame??false)||(PadButton(action)?.wasPressedThisFrame??false));
        /// <summary>화면 안내에 쓰는 키 이름. 마지막으로 쓴 것이 게임패드면 패드 버튼 이름.</summary>
        public static string Label(MarketAction action)=>UsingPad?PadLabel(action):Data.bindings[(int)action].Display;
        public static float Sensitivity=>Data.sensitivity;
        public static float VerticalSign=>Data.invertY?-1:1;

        // ---- 게임패드 (버튼 배치는 고정: Xbox 기준 이름) ----
        // 이동 왼쪽 스틱 · 시점 오른쪽 스틱 · A 점프 · X 상호작용 · Y 손전등 · B 앉기 · L3 달리기 · LT 돌려보기
        // RB 아이템 사용 · LB 건전지 · 십자키 좌/우 맨손/손전등 · 십자키 상/하 슬롯 · Start 일시정지 · A 다시 시작
        static ButtonControl PadButton(MarketAction action)
        {
            var p=Gamepad.current;if(p==null)return null;
            return action switch{
                MarketAction.Sprint=>p.leftStickButton,MarketAction.Jump=>p.buttonSouth,MarketAction.Interact=>p.buttonWest,
                MarketAction.Flashlight=>p.buttonNorth,MarketAction.Hands=>p.dpad.left,MarketAction.TorchSlot=>p.dpad.right,
                MarketAction.Inspect=>p.leftTrigger,MarketAction.Restart=>p.buttonSouth,MarketAction.Crouch=>p.buttonEast,
                MarketAction.UseItem=>p.rightShoulder,_=>null};
        }
        static bool PadHeld(MarketAction action)
        {
            var p=Gamepad.current;if(p==null)return false;
            switch(action){
                case MarketAction.Forward:return p.leftStick.ReadValue().y>.5f;
                case MarketAction.Backward:return p.leftStick.ReadValue().y<-.5f;
                case MarketAction.Left:return p.leftStick.ReadValue().x<-.5f;
                case MarketAction.Right:return p.leftStick.ReadValue().x>.5f;
                default:return PadButton(action)?.isPressed??false;
            }
        }
        static string PadLabel(MarketAction action)=>action switch{
            MarketAction.Forward=>"왼쪽 스틱 ↑",MarketAction.Backward=>"왼쪽 스틱 ↓",MarketAction.Left=>"왼쪽 스틱 ←",MarketAction.Right=>"왼쪽 스틱 →",
            MarketAction.Sprint=>"L3",MarketAction.Jump=>"A",MarketAction.Interact=>"X",MarketAction.Flashlight=>"Y",
            MarketAction.Hands=>"십자키 ←",MarketAction.TorchSlot=>"십자키 →",MarketAction.Inspect=>"LT",MarketAction.Restart=>"A",
            MarketAction.Crouch=>"B",MarketAction.UseItem=>"RB",_=>""};

        /// <summary>왼쪽 스틱 (이동). 패드가 없으면 0.</summary>
        public static Vector2 PadMove=>MarketSettings.InputBlocked||Gamepad.current==null?Vector2.zero:Gamepad.current.leftStick.ReadValue();
        /// <summary>오른쪽 스틱 (시점). 패드가 없으면 0.</summary>
        public static Vector2 PadLook=>MarketSettings.InputBlocked||Gamepad.current==null?Vector2.zero:Gamepad.current.rightStick.ReadValue();
        /// <summary>패드의 이 버튼을 이번 프레임에 눌렀는지 (설정 메뉴에 없는 고정 버튼용)</summary>
        public static bool PadPressed(System.Func<Gamepad,ButtonControl> pick){var p=Gamepad.current;return p!=null&&(pick(p)?.wasPressedThisFrame??false);}

        static int polledFrame=-1;static bool usingPad;
        /// <summary>마지막으로 쓴 입력 장치가 게임패드인지 (화면 안내를 패드 버튼으로 바꾸는 데 씀)</summary>
        public static bool UsingPad
        {
            get{
                if(polledFrame==Time.frameCount)return usingPad;
                polledFrame=Time.frameCount;
                var p=Gamepad.current;
                if(p!=null&&(p.leftStick.ReadValue().sqrMagnitude>.09f||p.rightStick.ReadValue().sqrMagnitude>.09f||p.buttonSouth.isPressed||p.buttonEast.isPressed||p.buttonWest.isPressed||p.buttonNorth.isPressed||p.startButton.isPressed||p.leftShoulder.isPressed||p.rightShoulder.isPressed||p.leftTrigger.isPressed||p.rightTrigger.isPressed||p.dpad.ReadValue().sqrMagnitude>.09f))usingPad=true;
                else{
                    var k=Keyboard.current;var m=UnityEngine.InputSystem.Mouse.current;
                    if((k!=null&&k.anyKey.wasPressedThisFrame)||(m!=null&&(m.leftButton.wasPressedThisFrame||m.rightButton.wasPressedThisFrame||m.delta.ReadValue().sqrMagnitude>9f)))usingPad=false;
                }
                return usingPad;
            }
        }
    }
}
