using UnityEngine;
using System.Collections.Generic;

namespace SpatialSense {
 public class SpatialSenseApp : MonoBehaviour {
  enum Page { Home, Scanner, Wifi, Sonar }
  Page page=Page.Home; bool recording; float timer; int samples; Vector3 euler, accel;
  readonly List<Vector3> history=new List<Vector3>();
  GUIStyle title, body, muted, btn;
  Texture2D bg, panel, normal, active;
  void Start(){ Screen.sleepTimeout=SleepTimeout.SystemSetting; if(SystemInfo.supportsGyroscope) Input.gyro.enabled=true; }
  void Update(){ accel=Input.acceleration; if(Input.gyro.enabled)euler=Input.gyro.attitude.eulerAngles; if(recording&&page==Page.Scanner){timer+=Time.deltaTime;if(timer>.15f){timer=0;history.Add(euler);if(history.Count>200)history.RemoveAt(0);samples++;}}}
  Texture2D Tex(Color c){var t=new Texture2D(1,1);t.SetPixel(0,0,c);t.Apply();return t;}
  void Init(){bg=Tex(new Color(.015f,.03f,.05f));panel=Tex(new Color(.045f,.09f,.13f));normal=Tex(new Color(.07f,.22f,.3f));active=Tex(new Color(.1f,.38f,.46f));title=new GUIStyle(GUI.skin.label){fontSize=25,fontStyle=FontStyle.Bold};title.normal.textColor=new Color(.25f,.88f,1);body=new GUIStyle(GUI.skin.label){fontSize=16,wordWrap=true};body.normal.textColor=Color.white;muted=new GUIStyle(body){fontSize=13};muted.normal.textColor=new Color(.68f,.77f,.84f);btn=new GUIStyle(GUI.skin.button){fontSize=16,fontStyle=FontStyle.Bold,wordWrap=true,fixedHeight=58};btn.normal.background=normal;btn.hover.background=active;btn.normal.textColor=Color.white;}
  void OnGUI(){if(title==null)Init();float scale=Mathf.Clamp(Screen.width/430f,.8f,1.2f);var old=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));float w=Screen.width/scale,h=Screen.height/scale,x=20,y=20;GUI.DrawTexture(new Rect(0,0,w,h),bg);GUI.Label(new Rect(x,y,w-40,40),"SPATIALSENSE",title);y+=48;GUI.Label(new Rect(x,y,w-40,30),"CENTRAL DE SENSORES",muted);y+=45;
   if(page!=Page.Home){if(Button("← VOLTAR",x,ref y,w)) {recording=false;page=Page.Home;} y+=8;}
   if(page==Page.Home){GUI.Label(new Rect(x,y,w-40,30),"Selecione um módulo",body);y+=42;
    if(Button("SCANNER INERCIAL\nOrientação e movimento",x,ref y,w))page=Page.Scanner;
    if(Button("MAPA WI-FI\nIntegração nativa em desenvolvimento",x,ref y,w))page=Page.Wifi;
    if(Button("SONAR ACÚSTICO\nCaptura e análise de eco em desenvolvimento",x,ref y,w))page=Page.Sonar;
    y+=8;GUI.DrawTexture(new Rect(x,y,w-40,130),panel);GUI.Label(new Rect(x+12,y+12,w-64,110),"Esta versão não depende do Google ARCore. O scanner inercial lê sensores reais, mas não mede distâncias nem cria geometria 3D.",muted);
   } else if(page==Page.Scanner){GUI.Label(new Rect(x,y,w-40,45),"SCANNER INERCIAL",title);y+=52;GUI.Label(new Rect(x,y,w-40,70),"Leitura em tempo real do giroscópio e acelerômetro. Não é um scanner de profundidade.",muted);y+=78;
    GUI.DrawTexture(new Rect(x,y,w-40,190),panel);GUI.Label(new Rect(x+12,y+12,w-64,30),"Giroscópio: "+(Input.gyro.enabled?"disponível":"indisponível"),body);GUI.Label(new Rect(x+12,y+52,w-64,30),"Ângulos: "+euler.ToString("F1"),body);GUI.Label(new Rect(x+12,y+92,w-64,30),"Aceleração: "+accel.ToString("F2"),body);GUI.Label(new Rect(x+12,y+132,w-64,30),"Amostras: "+samples,body);y+=205;
    if(Button(recording?"PAUSAR":"INICIAR REGISTRO",x,ref y,w))recording=!recording;
    if(Button("LIMPAR REGISTRO",x,ref y,w)){history.Clear();samples=0;recording=false;}
    GUI.Label(new Rect(x,y,w-40,55),recording?"Registro ativo. Movimente o aparelho lentamente.":"Registro pausado.",muted);
   } else if(page==Page.Wifi){GUI.Label(new Rect(x,y,w-40,45),"MAPA WI-FI",title);y+=55;GUI.Label(new Rect(x,y,w-40,220),"Este módulo precisa de integração Android nativa para ler RSSI/SSID e permissões do sistema. Ainda não está implementado; não mostraremos dados inventados.",body);
   } else {GUI.Label(new Rect(x,y,w-40,45),"SONAR ACÚSTICO",title);y+=55;GUI.Label(new Rect(x,y,w-40,250),"Este módulo exige emissão e gravação sincronizadas, permissões de microfone e calibração do hardware. Ainda não está implementado. A capacidade ultrassônica do aparelho precisa ser testada antes de informar distâncias.",body);}
   GUI.matrix=old;
  }
  bool Button(string text,float x,ref float y,float w){bool hit=GUI.Button(new Rect(x,y,w-40,62),text,btn);y+=72;return hit;}
 }
}