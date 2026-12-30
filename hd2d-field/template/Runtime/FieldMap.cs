using System;
using HD2DKit;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FIELDNAME
{
    // A round map in the corner, put away during a fight, and the whole map on M, on the right stick button, or on a touch of the round one. The game waits while the whole map is open.
    [DisallowMultipleComponent]
    public sealed class FieldMap : MonoBehaviour
    {
        [Serializable] public struct Page { public string name; public Texture2D art; public Rect world; }
        [Serializable] public struct Area { public string name; public int page; public Vector2 at; public float radius; public Vector2 label; }
        [Serializable] public struct Mark { public int page; public Vector2 at; public int icon; public string note; public bool always; public Vector2 noteAt; }
        public Page[] pages=Array.Empty<Page>();
        public Area[] areas=Array.Empty<Area>();
        public Mark[] marks=Array.Empty<Mark>();
        public Sprite[] icons=Array.Empty<Sprite>();
        public Sprite frame;
        public Shader shader;
        public string[] titles=Array.Empty<string>(); // one for each page
        public Transform rival; // the foe that lives here, shown on the map. May stay empty
        public float vaultFrom=9999,span=46,fight=24; // metres across the round map
        public const int Camp=0,Tomb=1,Arch=2,Nest=3,Dragon=4,Crystal=5,Hero=6,Tree=7;
        public bool Open=>sheet && sheet.enabled;
        public string Place {get;private set;}="";
        const float Size=212;

        // Set this from the game to add to what stops while the whole map is open: its own mover, touch controls and so on.
        public Behaviour[] pausing=Array.Empty<Behaviour>();
        // Say here which touches belong to another panel of the game.
        public Func<Vector2,bool> taken;

        HD2DHero hero;
        Canvas corner,sheet;
        RawImage small,big;
        RectTransform disc,smallHero,bigHero,smallDragon,bigDragon,board;
        RectTransform[] smallMarks,bigMarks;
        Text[] labels,tabs,notes;
        Text here,title,hint;
        Font font;
        int shown=-1;float scale,resume=1;Rect safe;readonly System.Collections.Generic.List<Behaviour> stopped=new();Vector2 heading=Vector2.down;

        static RectTransform Node(Transform parent,string id,Vector2 size)
        {
            var r=new GameObject(id,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);r.sizeDelta=size;return r;
        }
        RectTransform Icon(Transform parent,int i,float size)
        {
            var r=Node(parent,"Icon "+i,Vector2.one*size);
            var image=r.gameObject.AddComponent<Image>();image.sprite=icons[i];image.preserveAspect=true;image.raycastTarget=false;
            if(i==Dragon){var glow=r.gameObject.AddComponent<Outline>();glow.effectColor=new Color(1,.12f,.16f,.95f);glow.effectDistance=Vector2.one*size*.045f;}
            return r;
        }
        Text Label(Transform parent,string caption,int size,Color color,Vector2 box)
        {
            var t=Node(parent,"Text",box).gameObject.AddComponent<Text>();
            t.font=font;t.fontSize=size;t.color=color;t.text=caption;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;
            t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Overflow;
            foreach(var d in new[]{new Vector2(1.6f,-1.6f),new Vector2(-1.2f,1.2f)}){var o=t.gameObject.AddComponent<Outline>();o.effectColor=new Color(.05f,.03f,.10f,.9f);o.effectDistance=d;}
            return t;
        }
        Canvas Sheet(string id,int order)
        {
            var c=new GameObject(id,typeof(Canvas)).GetComponent<Canvas>();
            c.transform.SetParent(transform,false);c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=order;return c;
        }
        RawImage Picture(RectTransform r,bool round)
        {
            var i=r.gameObject.AddComponent<RawImage>();i.raycastTarget=false;i.material=new Material(shader);i.material.SetFloat("_Round",round?1:0);return i;
        }

        void Start()
        {
            hero=FindAnyObjectByType<HD2DHero>();
            font=Font.CreateDynamicFontFromOSFont(new[]{"Hiragino Mincho ProN W6","Hiragino Mincho ProN","Yu Mincho Demibold","Yu Mincho","Hiragino Sans","Noto Serif CJK JP","Arial"},24);
            var ivory=new Color(.97f,.94f,.86f);var gold=new Color(.98f,.82f,.55f);
            corner=Sheet("Round map",90);
            disc=Node(corner.transform,"Disc",Vector2.one*Size);
            small=Picture(disc,true);
            smallMarks=Array.ConvertAll(marks,m=>Icon(disc,m.icon,30));
            smallDragon=Icon(disc,Dragon,36);smallHero=Icon(disc,Hero,30);
            var ring=Node(disc,"Ring",Vector2.one*Size*1.235f);
            var edge=ring.gameObject.AddComponent<Image>();edge.sprite=frame;edge.raycastTarget=false;
            here=Label(disc,"",20,ivory,new Vector2(Size,28));here.rectTransform.anchoredPosition=new Vector2(0,-Size/2-40);
            hint=Label(disc,Application.isMobilePlatform?"Tap for the map":"M  map",15,gold,new Vector2(Size,22));hint.rectTransform.anchoredPosition=new Vector2(0,-Size/2-64);

            sheet=Sheet("Whole map",800);
            var dim=Node(sheet.transform,"Dim",Vector2.zero);dim.anchorMin=Vector2.zero;dim.anchorMax=Vector2.one;
            dim.gameObject.AddComponent<Image>().color=new Color(.035f,.025f,.065f,.97f);
            board=Node(sheet.transform,"Board",Vector2.one);
            big=Picture(board,false);
            bigMarks=Array.ConvertAll(marks,m=>Icon(board,m.icon,42));
            notes=Array.ConvertAll(marks,m=>Label(board,m.note??"",15,gold,new Vector2(120,20)));
            labels=Array.ConvertAll(areas,a=>Label(board,a.name,25,ivory,new Vector2(300,34)));
            bigDragon=Icon(board,Dragon,56);bigHero=Icon(board,Hero,44);
            title=Label(sheet.transform,"",30,gold,new Vector2(500,44));
            tabs=Array.ConvertAll(pages,p=>Label(sheet.transform,p.name,22,ivory,new Vector2(170,56)));
            var foot=Label(sheet.transform,Application.isMobilePlatform?"Bright: where you can walk      Tap to close":pages.Length>1?"Bright: where you can walk      Left / Right: page      M: close":"Bright: where you can walk      M: close",19,ivory,new Vector2(900,30));
            foot.name="Foot";foot.rectTransform.anchorMin=foot.rectTransform.anchorMax=new Vector2(.5f,0);foot.rectTransform.anchoredPosition=new Vector2(0,30);
            title.rectTransform.anchorMin=title.rectTransform.anchorMax=new Vector2(.5f,1);title.rectTransform.anchoredPosition=new Vector2(0,-34);
            for(int i=0;i<tabs.Length;i++){var r=tabs[i].rectTransform;r.anchorMin=r.anchorMax=new Vector2(0,1);r.anchoredPosition=new Vector2(120+i*180,-34);}
            sheet.enabled=false;
        }

        int PageOf(Vector2 p)=>p.y>vaultFrom?1:0;
        void Layout()
        {
            safe=Screen.safeArea;
            scale=Mathf.Min(safe.width/1500,safe.height/900);
            corner.scaleFactor=sheet.scaleFactor=Mathf.Max(scale,.35f);
            disc.anchorMin=disc.anchorMax=Vector2.one;
            float top=34;
            disc.anchoredPosition=new Vector2((safe.xMax-Screen.width)/corner.scaleFactor-Size/2-30,(safe.yMax-Screen.height)/corner.scaleFactor-Size/2-top);
            shown=-1;
        }

        static bool Over(RectTransform r,Vector2 p)=>RectTransformUtility.RectangleContainsScreenPoint(r,p);
        void Update()
        {
            if(!hero || pages.Length==0)return;
            if(Screen.safeArea!=safe)Layout();
            var keys=Keyboard.current;var stick=Gamepad.current;
            Vector2? tap=null;
            var touch=Touchscreen.current?.primaryTouch;
            if(touch!=null && touch.press.wasPressedThisFrame)tap=touch.position.ReadValue();
            else if(Open && Mouse.current?.leftButton.wasPressedThisFrame==true)tap=Mouse.current.position.ReadValue();
            if(tap.HasValue && taken!=null && taken(tap.Value))tap=null;
            bool toggle=keys?.mKey.wasPressedThisFrame==true || stick?.rightStickButton.wasPressedThisFrame==true;
            if(!Open){if(toggle || corner.enabled && tap.HasValue && Over(disc,tap.Value))Show(true);}
            else
            {
                int turn=(keys?.rightArrowKey.wasPressedThisFrame==true || stick?.dpad.right.wasPressedThisFrame==true?1:0)-(keys?.leftArrowKey.wasPressedThisFrame==true || stick?.dpad.left.wasPressedThisFrame==true?1:0);
                if(turn!=0)Turn((shown+turn+pages.Length)%pages.Length);
                bool onTab=false;
                if(tap.HasValue)for(int i=0;i<tabs.Length;i++)if(Over(tabs[i].rectTransform,tap.Value)){Turn(i);onTab=true;}
                if(toggle || keys?.escapeKey.wasPressedThisFrame==true || tap.HasValue && !onTab)Show(false);
            }
        }

        public void Show(bool value)
        {
            if(value==Open)return;
            if(value && Time.timeScale<=0)return; // something else holds the game
            sheet.enabled=value;corner.enabled=!value;
            if(value)
            {
                Time.timeScale=0;resume=1;
                void Hold(Behaviour b){if(b && b.enabled){b.enabled=false;stopped.Add(b);}}
                Hold(hero);foreach(var b in pausing)Hold(b);
                Turn(PageOf(Flat));
            }
            else
            {
                Time.timeScale=resume;
                foreach(var b in stopped)if(b)b.enabled=true;
                stopped.Clear();
            }
        }
        void OnDisable(){if(Open)Show(false);}

        Vector2 Flat=>new(hero.transform.position.x,hero.transform.position.z);
        public void Turn(int page)
        {
            shown=page;var p=pages[page];
            big.texture=p.art;
            float room=safe.width/sheet.scaleFactor-60,tall=safe.height/sheet.scaleFactor-126,ratio=p.world.width/p.world.height;
            board.sizeDelta=room/tall>ratio?new Vector2(tall*ratio,tall):new Vector2(room,room/ratio);
            board.anchoredPosition=new Vector2(0,-4);
            for(int i=0;i<tabs.Length;i++)tabs[i].color=i==page?new Color(.98f,.82f,.55f):new Color(.62f,.60f,.68f);
            title.text=page<titles.Length?titles[page]:p.name;
            for(int i=0;i<areas.Length;i++){labels[i].enabled=areas[i].page==page;labels[i].rectTransform.anchoredPosition=On(p,areas[i].label);}
            for(int i=0;i<marks.Length;i++)
            {
                bool on=marks[i].page==page;bigMarks[i].gameObject.SetActive(on);notes[i].enabled=on;
                bigMarks[i].anchoredPosition=On(p,marks[i].at);notes[i].rectTransform.anchoredPosition=On(p,marks[i].at)+Vector2.down*30+marks[i].noteAt;
            }
        }
        Vector2 On(Page p,Vector2 at)=>Vector2.Scale(new Vector2((at.x-p.world.x)/p.world.width-.5f,(at.y-p.world.y)/p.world.height-.5f),board.sizeDelta);

        void LateUpdate()
        {
            if(!hero || pages.Length==0 || scale<=0)return;
            var at=Flat;int page=PageOf(at);var p=pages[page];
            var way=hero.lastVelocity;
            if(way.sqrMagnitude>.01f)heading=new Vector2(way.x,way.z);
            var facing=Quaternion.Euler(0,0,Mathf.Atan2(-heading.x,heading.y)*Mathf.Rad2Deg);
            bool alive=rival && rival.gameObject.activeInHierarchy;
            var lair=alive?new Vector2(rival.position.x,rival.position.z):default;
            if(Open)
            {
                bigHero.gameObject.SetActive(shown==page);bigHero.anchoredPosition=On(pages[shown],at);bigHero.localRotation=facing;
                bigDragon.gameObject.SetActive(alive && shown==0);if(alive)bigDragon.anchoredPosition=On(pages[0],lair);
                return;
            }
            corner.enabled=!(alive && (lair-at).magnitude<fight); // out of the way of a fight. M still opens the whole map
            small.texture=p.art;
            small.material.SetVector("_View",new Vector4((at.x-p.world.x)/p.world.width,(at.y-p.world.y)/p.world.height,span/2/p.world.width,span/2/p.world.height));
            smallHero.localRotation=facing;
            void Put(RectTransform r,Vector2 to,bool keep)
            {
                var d=(to-at)*(Size/span);float most=Size/2-14;
                bool on=d.magnitude<most || keep;
                if(r.gameObject.activeSelf!=on)r.gameObject.SetActive(on);
                r.anchoredPosition=Vector2.ClampMagnitude(d,most);
            }
            for(int i=0;i<marks.Length;i++)if(marks[i].page==page)Put(smallMarks[i],marks[i].at,marks[i].always);else smallMarks[i].gameObject.SetActive(false);
            if(alive && page==0)Put(smallDragon,lair,true);else smallDragon.gameObject.SetActive(false);
            float best=float.MaxValue;string name="";
            foreach(var a in areas){if(a.page!=page)continue;float d=(a.at-at).magnitude-a.radius;if(d<best){best=d;name=a.name;}}
            if(name!=Place){Place=name;here.text=name;}
        }
        void OnDestroy(){if(small)Destroy(small.material);if(big)Destroy(big.material);}
    }
}
