using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

public class MainForm : Form
{
    readonly TextBox path = new TextBox();
    readonly ComboBox language = new ComboBox();
    readonly Button browse=new Button(), classify=new Button(), rename=new Button(), apply=new Button(), cancel=new Button(), export=new Button();
    readonly Label status=new Label();
    readonly DataGridView grid=new DataGridView();
    List<Entry> rows=new List<Entry>();
    CancellationTokenSource scan;
    bool busy, classification, applied;
    string statusZh="",statusEn="";
    bool En { get { return language.SelectedIndex==1; } }
    string T(string zh,string en){return En?en:zh;}
    void Message(string zh,string en){statusZh=zh;statusEn=en;status.Text=T(zh,en);}

    public MainForm(){
        Width=1080;Height=660;MinimumSize=new Size(780,400);StartPosition=FormStartPosition.CenterScreen;
        Font=SystemFonts.MessageBoxFont;AutoScaleMode=AutoScaleMode.Dpi;
        var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(10)};
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));Controls.Add(layout);
        var top=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,AutoSize=true};
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.Controls.Add(top,0,0);top.Controls.Add(path,0,0);top.Controls.Add(browse,1,0);top.Controls.Add(language,2,0);
        path.Dock=DockStyle.Fill;browse.AutoSize=true;language.DropDownStyle=ComboBoxStyle.DropDownList;
        language.Items.AddRange(new object[]{"简体中文","English"});language.AccessibleName="界面语言 / Interface language";
        var bar=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill,WrapContents=true};layout.Controls.Add(bar,0,1);
        foreach(var b in new[]{classify,rename,apply,cancel,export}){b.AutoSize=true;bar.Controls.Add(b);}
        grid.Dock=DockStyle.Fill;grid.ReadOnly=true;grid.RowHeadersVisible=false;grid.AllowUserToAddRows=false;grid.AllowUserToDeleteRows=false;
        grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;grid.Columns.Add("source","");grid.Columns.Add("target","");grid.Columns.Add("result","");
        layout.Controls.Add(grid,0,2);status.AutoSize=true;status.Margin=new Padding(4,8,4,4);layout.Controls.Add(status,0,3);
        string adjacent=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"AddonPackages");
        if(Directory.Exists(adjacent))path.Text=adjacent;
        language.SelectedIndexChanged+=delegate{Translate();Display();};
        language.SelectedIndex=CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="zh"?0:1;
        path.TextChanged+=delegate{rows.Clear();Display();IdleMessage();Buttons();};
        browse.Click+=delegate{using(var d=new FolderBrowserDialog()){d.Description=T("选择 VAR 包目录","Select the VAR package folder");if(Directory.Exists(path.Text))d.SelectedPath=path.Text;if(d.ShowDialog(this)==DialogResult.OK)path.Text=d.SelectedPath;}};
        classify.Click+=async delegate{await Preview(true);};rename.Click+=async delegate{await Preview(false);};
        apply.Click+=async delegate{await ApplyRows();};export.Click+=delegate{ExportRows();};
        cancel.Click+=delegate{if(scan!=null)scan.Cancel();};
        FormClosing+=delegate(object sender,FormClosingEventArgs e){if(busy){if(scan!=null)scan.Cancel();e.Cancel=true;}};
        IdleMessage();Buttons();
    }
    void IdleMessage(){Message("选择目录，然后预览要执行的操作。","Choose a folder, then preview an operation.");}
    void Translate(){
        Text=T("VAR 包整理工具","VAR Organizer");browse.Text=T("选择目录","Browse…");classify.Text=T("预览分类","Preview classification");
        rename.Text=T("预览文件名规范化","Preview renaming");apply.Text=T("执行变更","Apply changes");cancel.Text=T("取消扫描","Cancel scan");
        export.Text=T("导出记录…","Export records…");grid.Columns[0].HeaderText=T("原路径","Source path");
        grid.Columns[1].HeaderText=T("目标路径","Destination path");grid.Columns[2].HeaderText=T("处理记录","Result");status.Text=T(statusZh,statusEn);
    }
    void Buttons(){
        path.Enabled=browse.Enabled=classify.Enabled=rename.Enabled=language.Enabled=!busy;
        apply.Enabled=!busy && rows.Any(r=>r.Ready);cancel.Enabled=scan!=null;export.Enabled=!busy && rows.Count>0;
    }
    void Display(){
        grid.Rows.Clear();var batch=rows.OrderByDescending(r=>r.Ready).Select(r=>{
            var line=new DataGridViewRow();line.CreateCells(grid,r.Source,r.Target,Records.Note(r.Note,En));return line;
        }).ToArray();if(batch.Length>0)grid.Rows.AddRange(batch);
    }
    async Task Preview(bool mode){
        string dir=path.Text.Trim();if(!Directory.Exists(dir)){MessageBox.Show(this,T("找不到此目录。","Folder not found."),Text);return;}
        busy=true;classification=mode;applied=false;rows.Clear();Display();
        var active=new CancellationTokenSource();scan=active;Buttons();Message("正在枚举文件…","Listing files…");var w=Stopwatch.StartNew();
        var progress=new Progress<string>(s=>{if(scan==active)Message("正在读取 "+s,"Reading "+s);});
        try{
            rows=await Task.Run(()=>Packages.Scan(dir,mode,progress,active.Token));Display();int ready=rows.Count(r=>r.Ready);
            string sec=w.Elapsed.TotalSeconds.ToString("0.0");
            Message("共 "+rows.Count+" 条，可执行 "+ready+" 项，用时 "+sec+" 秒。",rows.Count+" records, "+ready+" changes ready, "+sec+" s.");
        }catch(OperationCanceledException){Message("扫描已取消。","Scan cancelled.");}
        catch(Exception e){Message("扫描失败："+e.Message,"Scan failed: "+Records.Note(e.Message,true));}
        finally{scan=null;active.Dispose();busy=false;Buttons();}
    }
    async Task ApplyRows(){
        var pending=rows.Where(r=>r.Ready).ToList();
        string msg=T("执行 "+pending.Count+" 项变更？","Apply "+pending.Count+" changes?");
        if(pending.Any(r=>r.Note.Contains("版本未知")))msg+=T("\n缺少版本号的包将使用建议版本 1。","\nPackages with unknown versions will use the proposed version 1.");
        if(MessageBox.Show(this,msg,Text,MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
        busy=true;Buttons();
        try{int done=await Task.Run(()=>Packages.Apply(pending));applied=true;Display();
            Message("已完成 "+done+" 项，未执行 "+(pending.Count-done)+" 项。",done+" completed, "+(pending.Count-done)+" not applied.");
        }finally{busy=false;Buttons();}
    }
    void ExportRows(){
        using(var dialog=new SaveFileDialog()){
            dialog.Filter=T("中英双语 CSV","Bilingual CSV")+"|*.csv|中文 CSV|*.csv|English CSV|*.csv";
            dialog.FileName="var-records-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".csv";dialog.DefaultExt="csv";
            if(dialog.ShowDialog(this)!=DialogResult.OK)return;
            try{Records.Export(dialog.FileName,rows,classification,applied,dialog.FilterIndex-1);Message("已导出："+dialog.FileName,"Exported: "+dialog.FileName);}
            catch(Exception e){MessageBox.Show(this,T("导出失败：","Export failed: ")+e.Message,Text);}
        }
    }
    [STAThread]public static void Main(){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new MainForm());}
}
