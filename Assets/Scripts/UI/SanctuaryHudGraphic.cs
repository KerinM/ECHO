using Echo.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>Lightweight north-up world map and original vector health/energy symbols.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SanctuaryHudGraphic : MaskableGraphic
    {
        public Transform player;
        public Transform[] fragments;
        public Transform[] portals;
        public Transform core;
        public float health = 1, stamina = 1;
        private static readonly Color Pink = new Color(1f,.42f,.66f);
        private static readonly Color Mint = new Color(.3f,.94f,.85f);
        private static readonly Color Ink = new Color(.035f,.045f,.08f,.92f);
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Box(vh,0,0,300,226,Ink); Box(vh,0,223,150,3,Pink); Box(vh,150,223,150,3,Mint);
            Box(vh,10,62,280,150,new Color(.09f,.14f,.17f,.94f));
            // Subtle grid and paths give geographic context, without a second camera.
            for(int i=1;i<8;i++) Box(vh,10+i*35,62,1,150,new Color(.4f,.7f,.7f,.08f));
            for(int i=1;i<5;i++) Box(vh,10,62+i*30,280,1,new Color(.4f,.7f,.7f,.08f));
            bool regionB = player != null && player.position.x > 100;
            Vector2[] route = regionB ? new[]{new Vector2(-27,-27),new Vector2(-15,-26),new Vector2(5,-15),new Vector2(20,7),new Vector2(7,6),new Vector2(-10,8),new Vector2(-10,27)}
                : new[]{new Vector2(-2,-29),new Vector2(-9,-24),new Vector2(-18,-13),new Vector2(-19,5),new Vector2(-12,-1),new Vector2(6,2),new Vector2(21,10),new Vector2(27,18),new Vector2(15,27),new Vector2(0,30)};
            for(int i=1;i<route.Length;i++) Line(vh,Map(route[i-1]),Map(route[i]),2,new Color(.75f,.79f,.68f,.36f));
            if(fragments!=null) foreach(Transform t in fragments) if(t!=null && t.gameObject.activeInHierarchy && (t.position.x>100)==regionB)
                Diamond(vh,World(t.position,regionB),5,Pink);
            if(portals!=null) foreach(Transform t in portals) if(t!=null && (t.position.x>100)==regionB)
                Ring(vh,World(t.position,regionB),5,Mint);
            if(!regionB && core!=null) Ring(vh,World(core.position,false),4,new Color(1,.84f,.52f));
            if(player!=null) {
                Vector2 p=World(player.position,regionB); float a=-player.eulerAngles.y*Mathf.Deg2Rad;
                Vector2 f=new Vector2(-Mathf.Sin(a),Mathf.Cos(a)); Vector2 r=new Vector2(f.y,-f.x);
                Triangle(vh,p+f*7,p-f*5-r*4,p-f*5+r*4,Color.white);
            }
            // Heart assembled from two lobes and a tapered lower half, not a font glyph.
            Disc(vh,new Vector2(19,40),4.3f,Pink);Disc(vh,new Vector2(26,40),4.3f,Pink);
            Triangle(vh,new Vector2(15,39),new Vector2(30,39),new Vector2(22.5f,29),Pink);
            Triangle(vh,new Vector2(25,24),new Vector2(17,14),new Vector2(23,14),Mint);
            Triangle(vh,new Vector2(20,7),new Vector2(28,17),new Vector2(22,17),Mint);
            Box(vh,39,33,245,7,new Color(1,1,1,.12f));Box(vh,39,12,245,7,new Color(1,1,1,.12f));
            Box(vh,39,33,245*Mathf.Clamp01(health),7,health<.25f?new Color(1,.25f,.25f):Pink);
            Box(vh,39,12,245*Mathf.Clamp01(stamina),7,Mint);
        }
        private static Vector2 Map(Vector2 p)=>new Vector2(150+p.x*3.35f,137+p.y*1.75f);
        private static Vector2 World(Vector3 p,bool b)=>Map(new Vector2(Mathf.Clamp(p.x-(b?200:0),-40,40),Mathf.Clamp(p.z,-40,40)));
        private static void Triangle(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Color color){int i=v.currentVertCount;v.AddVert(a,color,Vector2.zero);v.AddVert(b,color,Vector2.zero);v.AddVert(c,color,Vector2.zero);v.AddTriangle(i,i+1,i+2);}
        private static void Box(VertexHelper v,float x,float y,float w,float h,Color c){Triangle(v,new Vector2(x,y),new Vector2(x,y+h),new Vector2(x+w,y+h),c);Triangle(v,new Vector2(x,y),new Vector2(x+w,y+h),new Vector2(x+w,y),c);}
        private static void Line(VertexHelper v,Vector2 a,Vector2 b,float width,Color c){Vector2 n=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;Triangle(v,a-n,a+n,b+n,c);Triangle(v,a-n,b+n,b-n,c);}
        private static void Diamond(VertexHelper v,Vector2 p,float r,Color c){Triangle(v,p+Vector2.up*r,p+Vector2.right*r,p+Vector2.down*r,c);Triangle(v,p+Vector2.up*r,p+Vector2.down*r,p+Vector2.left*r,c);}
        private static void Disc(VertexHelper v,Vector2 p,float r,Color c){for(int i=0;i<16;i++){float a=i*Mathf.PI/8,b=(i+1)*Mathf.PI/8;Triangle(v,p,p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r,p+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*r,c);}}
        private static void Ring(VertexHelper v,Vector2 p,float r,Color c){for(int i=0;i<16;i++){float a=i*Mathf.PI/8,b=(i+1)*Mathf.PI/8;Line(v,p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r,p+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*r,1.5f,c);}}
    }
}
