using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.World
{
    /// <summary>One mesh of depth-softened light cards. Raycasts truncate beams at opaque scenery.</summary>
    [RequireComponent(typeof(MeshFilter),typeof(MeshRenderer))]
    public sealed class SanctuaryLightShafts : MonoBehaviour
    {
        [SerializeField] private Light sun;
        [SerializeField] private Vector3[] origins;
        private Mesh mesh;
        private Vector3[] vertices;
        private MaterialPropertyBlock properties;
        private MeshRenderer target;
        private float nextRefresh;
        private static readonly int Tint=Shader.PropertyToID("_Tint");
        private void Awake()
        {
            if(sun==null || origins==null || origins.Length==0){Debug.LogError("SanctuaryLightShafts: falta sol o anclas.",this);enabled=false;return;}
            mesh=new Mesh{name="Runtime_SoftLightShafts"};mesh.MarkDynamic();
            vertices=new Vector3[origins.Length*8];var uv=new Vector2[vertices.Length];var triangles=new int[origins.Length*12];
            for(int i=0;i<origins.Length*2;i++){
                int j=i*4,k=i*6;uv[j]=new Vector2(0,0);uv[j+1]=new Vector2(1,0);uv[j+2]=new Vector2(1,1);uv[j+3]=new Vector2(0,1);
                triangles[k]=j;triangles[k+1]=j+1;triangles[k+2]=j+2;triangles[k+3]=j;triangles[k+4]=j+2;triangles[k+5]=j+3;
            }
            mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;
            GetComponent<MeshFilter>().sharedMesh=mesh; target=GetComponent<MeshRenderer>();
            target.shadowCastingMode=ShadowCastingMode.Off;target.receiveShadows=false;properties=new MaterialPropertyBlock();
        }
        private void LateUpdate()
        {
            if(Time.time<nextRefresh)return;nextRefresh=Time.time+.2f;
            Vector3 direction=sun.transform.forward.normalized;
            float visibility=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.05f,.5f,-direction.y))*Mathf.Clamp01(sun.intensity);
            target.enabled=visibility>.01f;if(!target.enabled)return;
            for(int i=0;i<origins.Length;i++){
                Vector3 start=origins[i];float length=23f;
                if(Physics.Raycast(start,direction,out RaycastHit hit,length,~0,QueryTriggerInteraction.Ignore))length=hit.distance;
                Vector3 end=start+direction*length;
                Vector3 side=Vector3.Cross(direction,Vector3.forward).normalized;
                for(int q=0;q<2;q++){
                    Vector3 edge=q==0?side:Vector3.Cross(direction,side).normalized;int j=i*8+q*4;
                    vertices[j]=transform.InverseTransformPoint(start-edge*.25f);vertices[j+1]=transform.InverseTransformPoint(start+edge*.25f);
                    vertices[j+2]=transform.InverseTransformPoint(end+edge*1.7f);vertices[j+3]=transform.InverseTransformPoint(end-edge*1.7f);
                }
            }
            mesh.vertices=vertices;mesh.RecalculateBounds();
            properties.SetColor(Tint,new Color(1f,.84f,.63f,.065f*visibility));target.SetPropertyBlock(properties);
        }
        private void OnDestroy(){if(mesh!=null)Destroy(mesh);}
    }
}
