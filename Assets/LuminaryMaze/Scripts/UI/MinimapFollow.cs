using UnityEngine;
namespace LuminaryMaze {
 // كاميرا علوية مصغرة؛ اربط Target Texture بكائن RenderTexture ثم اعرضه في RawImage.
 [RequireComponent(typeof(Camera))]
 public sealed class MinimapFollow:MonoBehaviour {
  public Transform player;public float height=28f;public bool rotateWithPlayer=false;Camera cam;
  void Awake(){cam=GetComponent<Camera>();cam.orthographic=true;cam.orthographicSize=13f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.035f,.055f,.09f,1);cam.depth=-5;}
  void LateUpdate(){if(!player)return;transform.position=player.position+Vector3.up*height;transform.rotation=rotateWithPlayer?Quaternion.Euler(90,player.eulerAngles.y,0):Quaternion.Euler(90,0,0);}
 }
}