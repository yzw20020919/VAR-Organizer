using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

internal static class Records
{
    static readonly Dictionary<string,string> English = new Dictionary<string,string>
    {
        {"名称已规范","Name already follows the convention"},
        {"保留文件名中的版本","Keep the version from the filename"},
        {"版本未知，建议使用 1","Unknown version; version 1 proposed"},
        {"链接文件，跳过","Skipped linked file"},
        {"Clone 副本，跳过以免重复载入","Skipped Clone copy to avoid loading it twice"},
        {"未识别类型，保留原位","Unrecognized category; keep in place"},
        {"已在分类目录","Already in category folder"},
        {"目标同名，跳过","Skipped: destination name conflict"},
        {"已完成","Completed"},
        {"根 meta.json 缺失、重复或过大","Root meta.json is missing, duplicated or too large"},
        {"meta.json 无效","Invalid meta.json"},
        {"缺少标准 ZIP 尾记录，可能损坏或格式不受支持","Missing standard ZIP end record; possibly damaged or unsupported"},
        {"预览后源文件已变更","Source file changed after preview"},
        {"路径包含链接","Path contains a link"},
        {"无法解析目录位置","Cannot resolve the selected directory"},
        {"包名为空","Empty package name"},
        {"场景文件","Scenes"},{"资产+变形","Assets and morphs"},{"服装文件（复杂）","Mixed clothing"},
        {"服装文件","Clothing"},{"毛发文件","Hair"},{"游戏插件","Plugins"},{"人物预设","Appearance presets"},
        {"姿势文件","Poses"},{"资产文件","Assets"},{"变形文件","Morphs"},{"人物皮肤+材质","Skins and textures"},
        {"贴图文件","Decals"},{"音频文件","Audio"}
    };
    static readonly string[,] Prefix = {{"移动到 ","Move to "},{"跳过：","Skipped: "},{"目录跳过：","Directory skipped: "},{"未执行：","Not applied: "}};
    public static string Note(string raw, bool en)
    {
        if (!en || string.IsNullOrEmpty(raw)) return raw;
        string translated;
        if (English.TryGetValue(raw, out translated)) return translated;
        for (int i=0; i<Prefix.GetLength(0); i++)
            if (raw.StartsWith(Prefix[i,0],StringComparison.Ordinal))
                return Prefix[i,1]+Note(raw.Substring(Prefix[i,0].Length),true);
        return raw; // Preserve system diagnostics as returned by Windows.
    }
    static string Cell(string text)
    {
        text=text??"";
        var start=text.TrimStart();
        if ((start.Length>0 && "=+-@".IndexOf(start[0])>=0) ||
            (text.Length>0 && "\t\r\n".IndexOf(text[0])>=0)) text="'"+text;
        return "\""+text.Replace("\"","\"\"")+"\"";
    }
    static void Line(StreamWriter writer, params string[] fields)
    {
        writer.WriteLine(string.Join(",",fields.Select(Cell)));
    }
    public static void Export(string path,List<Entry> rows,bool classify,bool applied,int language)
    {
        // language: 0 = bilingual, 1 = Chinese, 2 = English
        string temp=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)),Guid.NewGuid().ToString("N")+".tmp");
        using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
        try {
            using(var writer=new StreamWriter(stream,new UTF8Encoding(true),4096,true)){
                string opZh=classify?"分类":"规范文件名", opEn=classify?"Classify":"Normalize names";
                string stageZh=applied?"执行后":"预览", stageEn=applied?"After apply":"Preview";
                if(language==0) Line(writer,"操作 / Operation","阶段 / Stage","原路径 / Source","目标路径 / Destination","处理记录（中文）","Result (English)");
                else if(language==1) Line(writer,"操作","阶段","原路径","目标路径","处理记录");
                else Line(writer,"Operation","Stage","Source","Destination","Result");
                foreach(var r in rows){
                    if(language==0) Line(writer,opZh+" / "+opEn,stageZh+" / "+stageEn,r.Source,r.Target,r.Note,Note(r.Note,true));
                    else if(language==1) Line(writer,opZh,stageZh,r.Source,r.Target,r.Note);
                    else Line(writer,opEn,stageEn,r.Source,r.Target,Note(r.Note,true));
                }
            }
            stream.Dispose();
            if(File.Exists(path)) File.Replace(temp,path,null); else File.Move(temp,path);
        } finally { stream.Dispose();if(File.Exists(temp))File.Delete(temp); }
    }
}
