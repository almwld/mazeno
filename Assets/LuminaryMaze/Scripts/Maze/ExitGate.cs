using UnityEngine;
namespace LuminaryMaze {
 public sealed class ExitGate:MonoBehaviour {
  void OnTriggerEnter(Collider other){if(other.GetComponent<RunnerController>()&&GameManager.Instance&&GameManager.Instance.State==RunState.Playing)GameManager.Instance.End(true);}
 }
}