using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Path = System.IO.Path;

namespace Almox
{
    internal sealed class MainWindow : Window
    {
        private readonly CultureInfo culture = CultureInfo.GetCultureInfo("pt-BR");
        private readonly StockStore stock;
        private bool history, entry=true;
        private string filter="Todos", query="", historyQuery="", historyFilter="Todas", selectedId, message="";
        private StackPanel body, left, right, filterBar, rows, modeBar;
        private TextBlock result, feedback, quickError;
        private TextBox search, units;
        private ComboBox picker;
        private Grid columns;
        private Button commit;
        private ScrollViewer pageScroll;
        private List<Item> Active { get { return stock.Data.Items.Where(i=>!i.Archived).ToList(); } }
        private static readonly string[] States={"Todos","Em dia","Estoque baixo","Sem estoque"};
        internal MainWindow(string directory)
        {
            stock=new StockStore(Path.Combine(directory,"estoque.db"));
            Title="Almox · Controle de estoque"; FontFamily=new FontFamily("Segoe UI"); FontSize=13; Background=V.B(V.Page);
            Width=Math.Min(1360,SystemParameters.WorkArea.Width); Height=Math.Min(900,SystemParameters.WorkArea.Height);
            MinWidth=Math.Min(740,SystemParameters.WorkArea.Width); MinHeight=Math.Min(520,SystemParameters.WorkArea.Height);
            WindowStartupLocation=WindowStartupLocation.CenterScreen; UseLayoutRounding=true;
            PreviewKeyDown+=delegate(object s,KeyEventArgs e){
                if(Keyboard.Modifiers!=ModifierKeys.Control)return;
                if(e.Key==Key.N){e.Handled=true;Edit(null);}
                if(e.Key==Key.F && search!=null){e.Handled=true;search.Focus();search.SelectAll();}
            };
            SizeChanged+=delegate{ArrangeCards();};
            Render();
        }
        private void Report(string text,bool error=false)
        {message=text;feedback.Text=text;feedback.Foreground=V.B(error?"#A1463E":V.Accent);}
        private void Navigate(bool ledger)
        {history=ledger;message="";Render();}
        private void Render()
        {
            var root=new DockPanel();Content=root;
            var header=V.Cols("Auto","*","Auto");header.Height=64;header.Margin=new Thickness(26,0,26,0);
            var brand=V.Stack(true); var mark=V.Box(V.Icon("cube",23,"#FFFFFF"),V.Accent,"Transparent",9);
            mark.Height=36;mark.Width=36;mark.VerticalAlignment=VerticalAlignment.Center;
            brand.Children.Add(mark);V.Gap(brand,9);brand.Children.Add(V.T("Almox",24,V.Ink,true));V.Add(header,brand,0);
            var nav=V.Stack(true);nav.Margin=new Thickness(30,0,8,0);nav.VerticalAlignment=VerticalAlignment.Center;
            nav.Children.Add(Nav("Visão geral","grid",!history,()=>Navigate(false)));V.Gap(nav,4);
            nav.Children.Add(Nav("Movimentações","swap",history,()=>Navigate(true)));V.Add(header,nav,1);
            var head=V.Box(header,"White",V.Line,0);head.BorderThickness=new Thickness(0,0,0,1);DockPanel.SetDock(head,Dock.Top);root.Children.Add(head);

            var foot=V.Cols("*","Auto");foot.Margin=new Thickness(24,0,24,0);foot.Height=30;
            feedback=V.T(message,11,V.Accent);V.Add(foot,feedback,0);
            var state=V.Stack(true);state.Children.Add(V.Dot("#338869",6));V.Gap(state,7);state.Children.Add(V.T("SQLite local",11,V.Muted));V.Add(foot,state,1);
            var fb=V.Box(foot,"#F9FAF7",V.Line,0);fb.BorderThickness=new Thickness(0,1,0,0);DockPanel.SetDock(fb,Dock.Bottom);root.Children.Add(fb);
            pageScroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
            root.Children.Add(pageScroll);body=V.Stack();body.MaxWidth=1600;body.Margin=new Thickness(26,19,26,20);pageScroll.Content=body;
            var title=V.Cols("*","Auto");var titles=V.Stack();titles.Children.Add(V.T(history?"Movimentações":"Painel de estoque",29,V.Ink,true));
            var date=DateTime.Now.ToString("dddd, d 'de' MMMM 'de' yyyy",culture);
            titles.Children.Add(V.T(Char.ToUpper(date[0],culture)+date.Substring(1),12,V.Muted));V.Add(title,titles,0);
            var add=V.Button("Novo item","plus",()=>Edit(null),true);add.Height=36;add.Padding=new Thickness(15,6,15,6);V.Add(title,add,1);
            body.Children.Add(title);V.Gap(body,18);columns=null;
            if(history){Ledger();return;}
            columns=V.Cols("300","16","*");body.Children.Add(columns);
            left=V.Stack();right=V.Stack();V.Add(columns,left,0);V.Add(columns,right,2);
            Summary();V.Gap(left,14);Quick();Inventory();V.Gap(right,14);Recent();ArrangeCards();
        }
        private void ArrangeCards()
        {
            if(columns==null || left==null || right==null)return;
            bool narrow=(ActualWidth>0?ActualWidth:Width)<1040;
            if(columns.RowDefinitions.Count==0){columns.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});columns.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});}
            columns.ColumnDefinitions[0].Width=narrow?new GridLength(1,GridUnitType.Star):new GridLength(ActualWidth>=1270?305:276);
            columns.ColumnDefinitions[1].Width=new GridLength(narrow?0:16);columns.ColumnDefinitions[2].Width=narrow?new GridLength(0):new GridLength(1,GridUnitType.Star);
            Grid.SetColumn(right,narrow?0:2);Grid.SetRow(right,0);Grid.SetRow(left,narrow?1:0);left.Margin=new Thickness(0,narrow?14:0,0,0);
        }
        private Button Nav(string label,string icon,bool active,Action action)
        {
            var b=V.Button(label,icon,action);b.Background=V.B(active?V.Pale:"White");b.BorderBrush=b.Background;b.Padding=new Thickness(12,7,12,7);return b;
        }
        private static Grid CardHeading(string name,string icon,string color=V.Ink)
        {
            var g=V.Cols("*","Auto");var p=V.Stack(true);p.Children.Add(V.Icon(icon,17,color));V.Gap(p,8);p.Children.Add(V.T(name,16,color,true));V.Add(g,p,0);return g;
        }
        private void Summary()
        {
            var items=Active;var panel=V.Stack();panel.Children.Add(CardHeading("Resumo do estoque","cube","White"));V.Gap(panel,17);
            string[] colors={"#92D9AB","#EBC37F","#EAA194"};
            int[] counts=States.Skip(1).Select(s=>items.Count(i=>i.Status==s)).ToArray();
            var mid=V.Cols("102","*");var ring=new Grid{Width=96,Height=96,HorizontalAlignment=HorizontalAlignment.Left};
            ring.Children.Add(new Donut(counts,colors));var center=V.Stack();center.HorizontalAlignment=HorizontalAlignment.Center;center.VerticalAlignment=VerticalAlignment.Center;
            center.Children.Add(V.T(items.Count.ToString("N0",culture),26,"White",true));((TextBlock)center.Children[0]).TextAlignment=TextAlignment.Center;
            center.Children.Add(V.T("itens",11,"#D3E2D8"));ring.Children.Add(center);V.Add(mid,ring,0);
            var labels=V.Stack();labels.VerticalAlignment=VerticalAlignment.Center;
            for(int i=0;i<counts.Length;i++){var row=V.Cols("Auto","*","Auto");row.Height=26;V.Add(row,V.Dot(colors[i]),0);var t=V.T(States[i+1],11.5,"#F2F6EF");t.Margin=new Thickness(7,0,3,0);V.Add(row,t,1);V.Add(row,V.T(counts[i].ToString(),12,"White",true),2);labels.Children.Add(row);}
            V.Add(mid,labels,1);panel.Children.Add(mid);V.Gap(panel,16);panel.Children.Add(new Border{Height=1,Background=V.B("#395B50")});V.Gap(panel,11);
            var total=V.Cols("*","Auto");V.Add(total,V.T("Unidades em estoque",12,"#D5E4D9"),0);V.Add(total,V.T(items.Sum(i=>(long)i.Quantity).ToString("N0",culture),19,"White",true),1);panel.Children.Add(total);
            left.Children.Add(V.Box(panel,V.Dark,"Transparent",12,18));
        }
        private void Quick()
        {
            var p=V.Stack();p.Children.Add(CardHeading("Movimentação rápida","swap"));V.Gap(p,13);modeBar=V.Stack(true);p.Children.Add(modeBar);
            V.Gap(p,12);p.Children.Add(V.T("Item do estoque",11.5,V.Muted,true));V.Gap(p,4);
            picker=new ComboBox{ItemsSource=Active,DisplayMemberPath="Label",Height=33,SelectedValuePath="Id",SelectedValue=selectedId,IsTextSearchEnabled=true};
            AutomationProperties.SetName(picker,"Item do estoque");TextSearch.SetTextPath(picker,"Name");
            var pickGrid=new Grid();pickGrid.Children.Add(picker);
            var hint=V.T("Selecionar item",12,V.Muted);hint.Margin=new Thickness(10,0,24,0);hint.IsHitTestVisible=false;
            hint.Visibility=picker.SelectedIndex<0?Visibility.Visible:Visibility.Collapsed;pickGrid.Children.Add(hint);p.Children.Add(pickGrid);V.Gap(p,10);
            p.Children.Add(V.T("Quantidade",11.5,V.Muted,true));V.Gap(p,4);units=V.Field("Quantidade","1");units.Height=32;units.TextAlignment=TextAlignment.Center;
            var step=V.Cols("33","*","33");
            V.Add(step,V.Button("−",null,()=>Step(-1)),0);V.Add(step,units,1);V.Add(step,V.Button("+",null,()=>Step(1)),2);
            units.Margin=new Thickness(4,0,4,0);p.Children.Add(step);V.Gap(p,12);
            commit=V.Button("Registrar entrada","down",Move,true);commit.Height=34;p.Children.Add(commit);quickError=V.T("",11,"#A1463E");quickError.TextWrapping=TextWrapping.Wrap;quickError.Visibility=Visibility.Collapsed;p.Children.Add(quickError);
            picker.SelectionChanged+=delegate{
                selectedId=picker.SelectedValue as string;
                hint.Visibility=selectedId==null?Visibility.Visible:Visibility.Collapsed;
                quickError.Visibility=Visibility.Collapsed;
                if(rows!=null && !history) FillRows();
            };
            Mode();left.Children.Add(V.Box(p,"White",V.Line,12,16));
        }
        private void Mode()
        {
            modeBar.Children.Clear();
            modeBar.Children.Add(Nav("Entrada","down",entry,()=>{entry=true;Mode();}));V.Gap(modeBar,5);
            modeBar.Children.Add(Nav("Saída","up",!entry,()=>{entry=false;Mode();}));
            string label=entry?"Registrar entrada":"Registrar saída";
            var content=V.Stack(true);content.Children.Add(V.Icon(entry?"down":"up",14,"White"));V.Gap(content,6);content.Children.Add(V.T(label,12,"White",true));commit.Content=content;AutomationProperties.SetName(commit,label);
        }
        private void Step(int change)
        {int n;if(!Int32.TryParse(units.Text,out n))n=1;units.Text=Math.Min(Int32.MaxValue,Math.Max(1L,(long)n+change)).ToString();}
        private void Move()
        {
            try{var id=selectedId;int n=V.Number(units,"Quantidade");stock.Move(id,n,entry,"");var i=Active.First(x=>x.Id==id);
                message=(entry?"Entrada":"Saída")+" registrada: "+n+" un. de "+i.Name+". Saldo: "+i.Quantity+" un.";Render();}
            catch(Exception ex){quickError.Text=ex.Message;quickError.Visibility=Visibility.Visible;Report(ex.Message,true);}
        }
        private Grid SearchField(string value,string placeholder,Action<string> changed)
        {
            var g=new Grid{Width=195,VerticalAlignment=VerticalAlignment.Center};var box=V.Field(placeholder,value);search=box;box.Height=32;box.Padding=new Thickness(32,4,8,4);g.Children.Add(box);
            var icon=V.Icon("search",14,V.Muted);icon.HorizontalAlignment=HorizontalAlignment.Left;icon.Margin=new Thickness(10,0,0,0);icon.IsHitTestVisible=false;g.Children.Add(icon);
            var hint=V.T(placeholder,11.5,V.Muted);hint.Margin=new Thickness(32,0,0,0);hint.IsHitTestVisible=false;hint.Visibility=value.Length==0?Visibility.Visible:Visibility.Collapsed;g.Children.Add(hint);
            box.TextChanged+=delegate{hint.Visibility=box.Text.Length==0?Visibility.Visible:Visibility.Collapsed;changed(box.Text);};return g;
        }
        private Button FilterButton(string label,bool active,Action action)
        {
            var b=V.Button(label,null,action);b.Padding=new Thickness(9,4,9,4);b.Background=V.B(active?V.Dark:"#F3F5F1");b.BorderBrush=b.Background;b.Content=V.T(label,11,active?"White":V.Muted,active);b.Margin=new Thickness(0,0,5,0);return b;
        }
        private void Inventory()
        {
            var p=V.Stack();var top=CardHeading("Inventário","list");top.Margin=new Thickness(16,14,16,0);
            V.Add(top,SearchField(query,"Buscar nome ou código",s=>{query=s;FillRows();}),1);p.Children.Add(top);
            filterBar=V.Stack(true);filterBar.Margin=new Thickness(16,10,12,12);p.Children.Add(filterBar);Filters();
            var header=TableHeader(false);p.Children.Add(header);rows=V.Stack();
            var scroll=new ScrollViewer{Content=rows,MaxHeight=300,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
            AlignHeader(scroll,header);
            p.Children.Add(scroll);result=V.T("",11,V.Muted);result.Margin=new Thickness(16,8,16,9);p.Children.Add(result);
            right.Children.Add(V.Box(p,"White",V.Line,12));FillRows();
        }
        private void Filters()
        {
            filterBar.Children.Clear();foreach(string state in States)
            {string s=state;int n=Active.Count(i=>s=="Todos"||i.Status==s);
            filterBar.Children.Add(FilterButton(s+"  "+n,filter==s,()=>{filter=s;Filters();FillRows();}));}
        }
        private static Grid TableGrid(bool ledger)
        { return ledger?V.Cols("123","1.6*","85","75","70","*"):V.Cols("2.15*","0.8*","0.70*","1.04*","62"); }
        private static void AlignHeader(ScrollViewer scroll,Border header)
        {
            scroll.ScrollChanged+=delegate {
                double gutter=scroll.ComputedVerticalScrollBarVisibility==Visibility.Visible?SystemParameters.VerticalScrollBarWidth:0;
                header.Padding=new Thickness(16,7,16+gutter,7);
            };
        }
        private static Border TableHeader(bool ledger)
        {
            var g=TableGrid(ledger);string[] labels=ledger?new[]{"DATA E HORA","ITEM","TIPO","UNIDADES","SALDO","OBSERVAÇÃO"}:new[]{"ITEM / CATEGORIA","CÓDIGO","SALDO","SITUAÇÃO",""};
            for(int i=0;i<labels.Length;i++)V.Add(g,V.T(labels[i],9.5,V.Muted,true),i);
            var b=V.Box(g,"#F4F6F2",V.Line,0);b.BorderThickness=new Thickness(0,1,0,1);b.Padding=new Thickness(16,7,16,7);return b;
        }
        private bool Match(string text,string term)
        {return culture.CompareInfo.IndexOf(text??"",term.Trim(),CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)>=0;}
        private void FillRows()
        {
            rows.Children.Clear();var list=Active.Where(i=>(filter=="Todos"||i.Status==filter)&&(Match(i.Name,query)||Match(i.Code,query)||Match(i.Category,query))).ToList();
            foreach(var i in list)
            {
                var g=TableGrid(false);var identity=V.Cols("40","*");
                var icon=V.Box(V.Icon(V.Glyph(i),20,"#497467"),"#EDF3ED","Transparent",7);
                icon.Width=32;icon.Height=32;icon.HorizontalAlignment=HorizontalAlignment.Left;icon.VerticalAlignment=VerticalAlignment.Center;V.Add(identity,icon,0);
                var names=V.Stack();names.VerticalAlignment=VerticalAlignment.Center;names.Children.Add(V.T(i.Name,12.5,V.Ink,true));names.Children.Add(V.T(i.Category,10.5,V.Muted));names.Margin=new Thickness(0,0,7,0);identity.ToolTip=i.Label;V.Add(identity,names,1);V.Add(g,identity,0);
                V.Add(g,V.T(i.Code,11.5,V.Muted),1);V.Add(g,V.T(i.Quantity.ToString("N0",culture)+" un.",12,V.Ink,true),2);V.Add(g,V.Badge(i.Status),3);
                var actions=V.Stack(true);
                actions.VerticalAlignment=VerticalAlignment.Center;
                actions.Children.Add(RowAction("Editar "+i.Name,"edit",()=>Edit(i)));
                V.Gap(actions,5);
                actions.Children.Add(RowAction("Excluir "+i.Name,"trash",()=>Delete(i)));
                V.Add(g,actions,4);
                var b=V.Box(g,selectedId==i.Id?"#F1F7F0":"White",V.Line,0);b.BorderThickness=new Thickness(0,0,0,1);b.Padding=new Thickness(16,0,16,0);b.Height=50;
                b.MouseLeftButtonUp+=delegate(object sender,MouseButtonEventArgs e){if(e.Handled)return;picker.SelectedValue=i.Id;Report("Selecionado para movimentação: "+i.Name);if(ActualWidth<1040)picker.BringIntoView();};
                rows.Children.Add(b);
            }
            if(list.Count==0){Empty(rows,Active.Count==0?"Seu estoque está vazio":"Nenhum item encontrado",Active.Count==0?"Use Novo item para cadastrar o primeiro produto.":"Tente outro termo ou filtro.");}
            result.Text=list.Count+" de "+Active.Count+(Active.Count==1?" item":" itens");
        }
        private static void Empty(StackPanel p,string title,string desc)
        {
            var empty=V.Stack();empty.HorizontalAlignment=HorizontalAlignment.Center;empty.Margin=new Thickness(10,24,10,26);
            empty.Children.Add(V.Icon("cube",26,"#7F9A8B"));V.Gap(empty,6);var t=V.T(title,14,V.Ink,true);t.TextAlignment=TextAlignment.Center;empty.Children.Add(t);empty.Children.Add(V.T(desc,12,V.Muted));p.Children.Add(empty);
        }
        private static Border FlowIcon(bool incoming)
        {var b=V.Box(V.Icon(incoming?"down":"up",14,incoming?V.Accent:"#A96842"),incoming?"#E6F3E8":"#FAEEE4","Transparent",7);b.Height=b.Width=28;b.HorizontalAlignment=HorizontalAlignment.Left;b.VerticalAlignment=VerticalAlignment.Center;return b;}
        private void Recent()
        {
            var p=V.Stack();var title=CardHeading("Histórico recente","clock");var all=V.Button("Ver histórico","arrow",()=>Navigate(true));all.Padding=new Thickness(8,3,8,3);all.BorderBrush=V.B("White");V.Add(title,all,1);p.Children.Add(title);V.Gap(p,6);
            foreach(var m in stock.Data.History.Take(3))
            {var g=V.Cols("38","*","Auto","82");g.Height=35;V.Add(g,FlowIcon(m.Delta>0),0);V.Add(g,V.T(m.Name,12,V.Ink,true),1);V.Add(g,V.T(Signed(m.Delta)+" un.",12,m.Delta>0?V.Accent:"#9C6140",true),2);
            var d=V.T(m.Utc.ToLocalTime().ToString("dd/MM HH:mm"),10.5,V.Muted);d.TextAlignment=TextAlignment.Right;V.Add(g,d,3);p.Children.Add(g);}
            if(stock.Data.History.Count==0)p.Children.Add(V.T("As entradas e saídas aparecerão aqui.",12,V.Muted));
            right.Children.Add(V.Box(p,"White",V.Line,12,16));
        }
        private static string Signed(int n){return n>0?"+"+n:n.ToString();}
        private void Ledger()
        {
            var p=V.Stack();var top=CardHeading("Histórico do estoque","clock");top.Margin=new Thickness(16,15,16,0);
            V.Add(top,SearchField(historyQuery,"Buscar nome ou código",s=>{historyQuery=s;FillHistory();}),1);p.Children.Add(top);
            filterBar=V.Stack(true);filterBar.Margin=new Thickness(16,12,16,12);p.Children.Add(filterBar);LedgerFilters();
            var header=TableHeader(true);p.Children.Add(header);rows=V.Stack();
            var scroll=new ScrollViewer{Content=rows,MaxHeight=Math.Max(280,SystemParameters.WorkArea.Height-350),VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            AlignHeader(scroll,header);p.Children.Add(scroll);
            result=V.T("",11,V.Muted);result.Margin=new Thickness(16,9,16,10);p.Children.Add(result);body.Children.Add(V.Box(p,"White",V.Line,12));FillHistory();
        }
        private void LedgerFilters()
        {
            filterBar.Children.Clear();foreach(string name in new[]{"Todas","Entradas","Saídas"})
            {string n=name;filterBar.Children.Add(FilterButton(n,n==historyFilter,()=>{historyFilter=n;LedgerFilters();FillHistory();}));}
        }
        private void FillHistory()
        {
            rows.Children.Clear();int count=0;
            foreach(var m in stock.Data.History.Where(m=>(historyFilter=="Todas"||(historyFilter=="Entradas")== (m.Delta>0))&&(Match(m.Name,historyQuery)||Match(m.Code,historyQuery))))
            {
                count++;var g=TableGrid(true);V.Add(g,V.T(m.Utc.ToLocalTime().ToString("dd/MM/yy  HH:mm"),12,V.Muted),0);
                var names=V.Stack();names.Children.Add(V.T(m.Name,12,V.Ink,true));names.Children.Add(V.T(m.Code,10.5,V.Muted));V.Add(g,names,1);
                V.Add(g,V.T(m.Delta>0?"Entrada":"Saída",12,m.Delta>0?V.Accent:"#9C6140",true),2);
                V.Add(g,V.T(Signed(m.Delta),12,V.Ink,true),3);V.Add(g,V.T(m.Balance+" un.",12),4);
                var note=V.T(String.IsNullOrEmpty(m.Note)?"—":m.Note,12,V.Muted);note.ToolTip=m.Note;V.Add(g,note,5);
                var b=V.Box(g,"White",V.Line,0);b.BorderThickness=new Thickness(0,0,0,1);b.Padding=new Thickness(16,6,16,6);rows.Children.Add(b);
            }
            if(count==0)Empty(rows,"Nenhuma movimentação","Os registros que correspondem à busca aparecem aqui.");
            result.Text=count+(count==1?" movimentação":" movimentações");
        }
        private static Button RowAction(string label,string icon,Action action)
        {
            var button=V.Button("",icon,action);
            button.Height=26;
            button.Width=27;
            button.Padding=new Thickness(4);
            button.ToolTip=label;
            AutomationProperties.SetName(button,label);
            return button;
        }

        private void Delete(Item item)
        {
            string balance=item.Quantity==0 ? "O saldo atual é zero." :
                "Será registrada uma saída de "+item.Quantity.ToString("N0",culture)+" un. para zerar o saldo.";
            string prompt="Excluir permanentemente “"+item.Name+"” ("+item.Code+")?\n\n"+balance+
                " O histórico continuará disponível em Movimentações.";
            if(MessageBox.Show(this,prompt,"Excluir item",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)
                return;
            try
            {
                stock.Delete(item);
                if(selectedId==item.Id) selectedId=null;
                message="Item excluído: "+item.Name;
                Render();
            }
            catch(Exception ex){Report(ex.Message,true);}
        }

        private void Edit(Item item)
        {
            var d=new ItemDialog(stock,item){Owner=this};
            if(d.ShowDialog()==true){selectedId=d.ResultId;message=d.ResultMessage;query="";filter="Todos";Render();}
        }
    }
    internal sealed class Donut : FrameworkElement
    {
        readonly int[] counts;readonly string[] colors;
        internal Donut(int[] values,string[] palette){counts=values;colors=palette;}
        protected override void OnRender(DrawingContext dc)
        {
            var center=new Point(ActualWidth/2,ActualHeight/2);double r=Math.Max(1,Math.Min(ActualWidth,ActualHeight)/2-6);
            dc.DrawEllipse(null,new Pen(V.B("#36594B"),9),center,r,r);
            double total=counts.Sum(),a=-Math.PI/2;if(total==0)return;
            for(int i=0;i<counts.Length;i++)
            {
                if(counts[i]==0)continue;
                var pen=new Pen(V.B(colors[i]),9);double span=counts[i]*Math.PI*2/total;
                if(counts[i]==total){dc.DrawEllipse(null,pen,center,r,r);return;}
                double gap=Math.Min(.035,span/4);double start=a+gap,end=a+span-gap;
                var geom=new StreamGeometry();using(var c=geom.Open()){
                    c.BeginFigure(new Point(center.X+r*Math.Cos(start),center.Y+r*Math.Sin(start)),false,false);
                    c.ArcTo(new Point(center.X+r*Math.Cos(end),center.Y+r*Math.Sin(end)),new Size(r,r),0,end-start>Math.PI,SweepDirection.Clockwise,true,false);}
                dc.DrawGeometry(null,pen,geom);a+=span;
            }
        }
    }
}
