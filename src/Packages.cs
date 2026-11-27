using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Threading;
using System.Diagnostics;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Drawing;

public class Entry {
 public string Source, Target, Note;
 public long Size, Stamp;
 public bool Ready;
}
public static class Packages {
 static readonly Regex Standard=new Regex(@"^[^.]+\.[^.]+\.\d+$");
 static readonly Regex Clone=new Regex(@"\.var(?:\(clone\))+$",RegexOptions.IgnoreCase);
 static readonly string[] Devices={"CON","PRN","AUX","NUL","COM1","COM2","COM3","COM4","COM5","COM6","COM7","COM8","COM9","LPT1","LPT2","LPT3","LPT4","LPT5","LPT6","LPT7","LPT8","LPT9"};
 static string Part(string s) {
  foreach(char c in Path.GetInvalidFileNameChars()) s=s.Replace(c,'_');
  s=Regex.Replace(s.Trim(),@"[.\s]+","_").Trim('_');
  if(s.Length>120)s=s.Substring(0,120);
  return Devices.Contains(s,StringComparer.OrdinalIgnoreCase)?"_"+s:s;
 }
 static string Field(Dictionary<string,object> meta,string key) {
  object v;return meta.TryGetValue(key,out v) && v is string?Part((string)v):"";
 }
 static string Name(string stem, Dictionary<string,object> meta,out string reason) {
  reason="名称已规范"; if(Standard.IsMatch(stem))return stem+".var";
  var parts=stem.Split('.');string author=Field(meta,"creatorName"),pkg=Field(meta,"packageName");
  if(author=="")author=parts.Length>1?Part(parts[0]):"VamTools";
  if(pkg=="")pkg=parts.Length>=2 && !Regex.IsMatch(parts[1],@"^\d+$")?Part(parts[1]):Part(stem);
  if(author=="")author="VamTools"; if(pkg=="")throw new InvalidDataException("包名为空");
  bool known=parts.Length>=2 && Regex.IsMatch(parts.Last(),@"^\d+$");
  reason=known?"保留文件名中的版本":"版本未知，建议使用 1";
  return author+"."+pkg+"."+(known?parts.Last():"1")+".var";
 }
 static string Category(ZipArchive z) {
  var kinds=new HashSet<string>();
  foreach(var e in z.Entries){
   string n=e.FullName.Replace('\\','/').TrimStart('/').ToLowerInvariant(),ext=Path.GetExtension(n);
   if(ext=="")continue;
   if((n.StartsWith("saves/") && ext==".json") || n.StartsWith("custom/subscene/"))kinds.Add("场景文件");
   else if(n.StartsWith("custom/clothing/") || n.StartsWith("custom/atom/person/clothing/"))kinds.Add("服装文件");
   else if(n.StartsWith("custom/hair/") || n.StartsWith("custom/atom/person/hair/"))kinds.Add("毛发文件");
   else if(n.StartsWith("custom/atom/person/morphs/") || ext==".vmi" || ext==".vmb")kinds.Add("变形文件");
   else if(n.StartsWith("custom/scripts/") && (ext==".cs" || ext==".cslist" || ext==".dll"))kinds.Add("游戏插件");
   else if(n.StartsWith("custom/assets/") || ext==".assetbundle" || ext==".xps")kinds.Add("资产文件");
   else if(n.StartsWith("custom/atom/person/pose/"))kinds.Add("姿势文件");
   else if(n.StartsWith("custom/atom/person/appearance/"))kinds.Add("人物预设");
   else if(n.StartsWith("custom/atom/person/skin/") || n.StartsWith("custom/atom/person/textures/"))kinds.Add("人物皮肤+材质");
   else if(n.StartsWith("custom/atom/person/decals/"))kinds.Add("贴图文件");
   else if(n.StartsWith("custom/audio/") || n.StartsWith("custom/sounds/"))kinds.Add("音频文件");
  }
  if(kinds.Contains("场景文件"))return "场景文件";
  if(kinds.Contains("服装文件") && kinds.Count>1)return "服装文件（复杂）";
  if(kinds.Contains("资产文件") && kinds.Contains("变形文件"))return "资产+变形";
  foreach(string k in new[]{"服装文件","毛发文件","游戏插件","人物预设","姿势文件","资产文件","变形文件","人物皮肤+材质","贴图文件","音频文件"})if(kinds.Contains(k))return k;
  return null;
 }
 static bool Link(string p){return (File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0;}
 static bool Equal(string a,string b){return string.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
 [System.Runtime.InteropServices.DllImport("kernel32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,SetLastError=true)]
 static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr security,uint creation,uint flags,IntPtr template);
 [System.Runtime.InteropServices.DllImport("kernel32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,SetLastError=true)]
 static extern uint GetFinalPathNameByHandle(Microsoft.Win32.SafeHandles.SafeFileHandle handle,StringBuilder path,uint length,uint flags);
 static string ResolveRoot(string root){
  using(var handle=CreateFile(root,0,7,IntPtr.Zero,3,0x02000000,IntPtr.Zero)){
   if(handle.IsInvalid)throw new System.ComponentModel.Win32Exception();
   var path=new StringBuilder(32768);
   uint len=GetFinalPathNameByHandle(handle,path,(uint)path.Capacity,0);
   if(len==0 || len>=path.Capacity)throw new IOException("无法解析目录位置");
   string name=path.ToString();
   if(name.StartsWith(@"\\?\UNC\",StringComparison.OrdinalIgnoreCase))return @"\\"+name.Substring(8);
   return name.StartsWith(@"\\?\")?name.Substring(4):name;
  }
 }
 // A standard ZIP end record is within the last 22 + 65535 bytes.
 static ZipArchive OpenPackage(string path,byte[] tail){
  var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
  try{
   int count=(int)Math.Min(stream.Length,tail.Length);stream.Seek(-count,SeekOrigin.End);
   int n=0;while(n<count){int read=stream.Read(tail,n,count-n);if(read==0)break;n+=read;}
   for(int i=n-22;i>=0;i--){
    if(tail[i]==0x50 && tail[i+1]==0x4b && tail[i+2]==5 && tail[i+3]==6){
     stream.Position=0;return new ZipArchive(stream,ZipArchiveMode.Read,false);
    }
   }
   throw new InvalidDataException("缺少标准 ZIP 尾记录，可能损坏或格式不受支持");
  }catch{stream.Dispose();throw;}
 }
 public static List<Entry> Scan(string root,bool classify){return Scan(root,classify,null,CancellationToken.None);}
 public static List<Entry> Scan(string root,bool classify,IProgress<string> progress,CancellationToken token){
  var tail=new byte[65557];var clock=Stopwatch.StartNew();
  root=ResolveRoot(Path.GetFullPath(root)); var list=new List<Entry>();var dirs=new Stack<string>();dirs.Push(root);
  while(dirs.Count>0){
   token.ThrowIfCancellationRequested();var dir=dirs.Pop();
   try{
    if(Link(dir))continue;
    foreach(string sub in Directory.GetDirectories(dir))dirs.Push(sub);
    foreach(string path in Directory.GetFiles(dir)){
     if(token.IsCancellationRequested)break;string file=Path.GetFileName(path);bool clone=Clone.IsMatch(file);
     if(!file.EndsWith(".var",StringComparison.OrdinalIgnoreCase) && !clone)continue;
     var row=new Entry{Source=path,Target=path};list.Add(row);if(progress!=null && (list.Count==1 || clock.ElapsedMilliseconds>=160)){progress.Report(list.Count+" | "+file);clock.Restart();}
     try{
      if(Link(path)){row.Note="链接文件，跳过";continue;}
      if(clone){row.Note="Clone 副本，跳过以免重复载入";continue;}
      var info=new FileInfo(path);row.Size=info.Length;row.Stamp=info.LastWriteTimeUtc.Ticks;
      using(var z=OpenPackage(path,tail)){
       var metas=z.Entries.Where(x=>Equal(x.FullName,"meta.json")).ToList();
       if(metas.Count!=1 || metas[0].Length>16777216)throw new InvalidDataException("根 meta.json 缺失、重复或过大");
       Dictionary<string,object> meta;
       using(var r=new StreamReader(metas[0].Open(),Encoding.UTF8,true)){
        meta=new JavaScriptSerializer{MaxJsonLength=16777216}.Deserialize<Dictionary<string,object>>(r.ReadToEnd());
       }
       if(meta==null)throw new InvalidDataException("meta.json 无效");
       if(classify){
        string c=Category(z);if(c==null){row.Note="未识别类型，保留原位";continue;}
        row.Target=Path.Combine(root,c,file);row.Note=Equal(path,row.Target)?"已在分类目录":"移动到 "+c;
       }else{
        string why;string name=Name(Path.GetFileNameWithoutExtension(file),meta,out why);row.Target=Path.Combine(dir,name);row.Note=why;
       }
       row.Ready=!Equal(path,row.Target);
      }
     }catch(Exception e){row.Ready=false;row.Note="跳过："+e.Message;}
    }
   }catch(Exception e){list.Add(new Entry{Source=dir,Target=dir,Note="目录跳过："+e.Message});}
  }
  token.ThrowIfCancellationRequested();foreach(var g in list.Where(x=>x.Ready).GroupBy(x=>x.Target,StringComparer.OrdinalIgnoreCase).ToList()){
   if(g.Count()>1 || File.Exists(g.Key) || Directory.Exists(g.Key))
    foreach(var x in g){x.Ready=false;x.Note="目标同名，跳过";}
  }
  return list;
 }
 static void CheckTree(string dir){for(var d=new DirectoryInfo(dir);d!=null;d=d.Parent)if(d.Exists && Link(d.FullName))throw new IOException("路径包含链接");}
 public static int Apply(IEnumerable<Entry> rows){
  int done=0;
  foreach(var x in rows.Where(x=>x.Ready)){
   try{
    CheckTree(Path.GetDirectoryName(x.Source));CheckTree(Path.GetDirectoryName(x.Target));
    var f=new FileInfo(x.Source);
    if(!f.Exists || Link(x.Source) || f.Length!=x.Size || f.LastWriteTimeUtc.Ticks!=x.Stamp)throw new IOException("预览后源文件已变更");
    Directory.CreateDirectory(Path.GetDirectoryName(x.Target));File.Move(x.Source,x.Target);
    x.Note="已完成";done++;
   }catch(Exception e){x.Note="未执行："+e.Message;}x.Ready=false;
  }
  return done;
 }
}

