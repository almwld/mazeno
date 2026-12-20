using UnityEngine;
namespace LuminaryMaze {
 public sealed class GemPickup:MonoBehaviour {
  public int points=10;public float spin=90f,bob=.2f;Vector3 origin;
  void Start(){origin=transform.position;}
  void Update(){transform.Rotate(Vector3.up,spin*Time.deltaTime,Space.World);transform.position=origin+Vector3.up*(Mathf.Sin(Time.time*2f)*bob);}
  void OnTriggerEnter(Collider other){if(other.GetComponent<RunnerController>()){GameManager.Instance?.AddGem(points);Destroy(gameObject);}}
 }
}