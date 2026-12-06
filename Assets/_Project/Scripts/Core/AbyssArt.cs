using UnityEngine;

namespace Abyss.Core
{
    /// <summary>Small original pixel sprites generated in code; no third-party assets or licensing baggage.</summary>
    public static class AbyssArt
    {
        static Sprite _player, _shade, _fungus, _stalker, _boss, _mushroom, _stone, _orb;
        public static Sprite Player => _player ?? (_player = Make(16, 24, new Color32(38, 26, 34, 255), new Color32(208, 178, 142, 255), new Color32(98, 192, 141, 255), 0));
        public static Sprite Shade => _shade ?? (_shade = Make(20, 18, new Color32(35, 20, 39, 255), new Color32(125, 79, 145, 255), new Color32(222, 120, 172, 255), 1));
        public static Sprite Fungus => _fungus ?? (_fungus = Make(20, 18, new Color32(30, 49, 43, 255), new Color32(106, 163, 113, 255), new Color32(195, 215, 130, 255), 2));
        public static Sprite Stalker => _stalker ?? (_stalker = Make(22, 22, new Color32(47, 25, 34, 255), new Color32(159, 70, 74, 255), new Color32(241, 165, 105, 255), 3));
        public static Sprite Boss => _boss ?? (_boss = Make(40, 38, new Color32(22, 24, 32, 255), new Color32(96, 59, 86, 255), new Color32(220, 112, 121, 255), 4));
        public static Sprite Mushroom => _mushroom ?? (_mushroom = Make(22, 20, new Color32(24, 41, 35, 255), new Color32(86, 139, 100, 255), new Color32(211, 130, 135, 255), 5));
        public static Sprite Stone => _stone ?? (_stone = Make(16, 16, new Color32(26, 27, 39, 255), new Color32(61, 60, 77, 255), new Color32(102, 88, 104, 255), 6));
        public static Sprite Orb => _orb ?? (_orb = Make(12, 12, new Color32(41, 35, 42, 255), new Color32(182, 144, 88, 255), new Color32(255, 217, 135, 255), 7));
        static Sprite Make(int w, int h, Color dark, Color mid, Color light, int kind)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var p = new Color[w*h];
            for (int y=0;y<h;y++) for (int x=0;x<w;x++)
            {
                float nx=(x-w*.5f)/(w*.5f), ny=(y-h*.5f)/(h*.5f);
                bool shape = nx*nx + ny*ny*.72f < .88f;
                if (kind==0) shape = (y>2 && y<h-5 && Mathf.Abs(x-w/2)<=5) || (y>=h-8 && Mathf.Abs(x-w/2)<=7);
                if (kind==4) shape = nx*nx+ny*ny<.88f;
                if (!shape) { p[y*w+x]=Color.clear; continue; }
                Color c = ((x/3+y/3)%4==0)?dark:mid;
                if (y>h*.66f && (kind==0 || kind==4)) c=dark;
                if ((y>h*.6f && y<h*.74f && (x==w/3 || x==w*2/3)) || (kind==0 && y==h-6 && Mathf.Abs(x-w/2)<=1)) c=light;
                if (kind==7 && (x==w/2 || y==h/2)) c=light;
                if (kind==5 && y>h*.58f) c=light;
                p[y*w+x]=c;
            }
            t.SetPixels(p); t.Apply(false, true);
            return Sprite.Create(t,new Rect(0,0,w,h),new Vector2(.5f,.5f),16);
        }
    }
}
