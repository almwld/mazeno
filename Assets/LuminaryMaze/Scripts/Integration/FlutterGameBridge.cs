using UnityEngine;
using System;
namespace LuminaryMaze {
 // نقطة تكامل اختيارية؛ لا تتطلب حزمة Flutter عند تشغيل Unity منفرداً.
 public sealed class FlutterGameBridge:MonoBehaviour {
  public static FlutterGameBridge Instance{get;private set;}
  public event Action<string> MessageReceived;
  void Awake(){if(Instance&&Instance!=this){Destroy(gameObject);return;}Instance=this;DontDestroyOnLoad(gameObject);}
  public void ReceiveFromFlutter(string json){MessageReceived?.Invoke(json);if(json.Contains("\"action\":\"start\""))GameManager.Instance?.StartRun();else if(json.Contains("\"action\":\"pause\""))GameManager.Instance?.Pause();else if(json.Contains("\"action\":\"resume\""))GameManager.Instance?.Resume();}
  public void SendToFlutter(string json){
#if UNITY_ANDROID && !UNITY_EDITOR
   using(var unity= new AndroidJavaClass("com.unity3d.player.UnityPlayer")){var activity=unity.GetStatic<AndroidJavaObject>("currentActivity");activity.Call("runOnUiThread",new AndroidJavaRunnable(()=>Debug.Log("LuminaryMaze event: "+json)));}
#else
   Debug.Log("LuminaryMaze event: "+json);
#endif
  }
  void OnDestroy(){if(Instance==this)Instance=null;}
 }
}