using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;

// WinForms logic without pixels: controls, data binding, text boxes, lists, trees, grids, layout, clipboard, converters. One line per case.
static class P {
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    static Thread dog; static volatile string cur; static long started;
    static string Show(object o) {
        if (o == null) return "null";
        if (o is string) return "'" + o + "'";
        var f = o as IFormattable; if (f != null && !(o is Enum)) return f.ToString(null, CultureInfo.InvariantCulture);
        var a = o as IEnumerable;
        if (a != null) { var l = new List<string>(); foreach (var x in a) l.Add(Show(x)); return "[" + string.Join(",", l.ToArray()) + "]"; }
        return Convert.ToString(o, CultureInfo.InvariantCulture);
    }
    static void Case(string id, Func<object> body) {
        cur = id; started = Environment.TickCount;
        string r;
        try { r = Show(body()); }
        catch (Exception e) { r = "THROW " + e.GetType().FullName + " | " + e.Message; }
        Console.WriteLine(id + "\t" + r.Replace("\r", "\\r").Replace("\n", "\\n"));
        cur = null;
    }
    static void Case(string id, Action a) { Case(id, () => { a(); return "ok"; }); }
    static Form Shown(params Control[] cs) {
        var f = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(10, 10), ClientSize = new Size(400, 300), ShowInTaskbar = false };
        foreach (var c in cs) f.Controls.Add(c);
        f.Show(); Application.DoEvents();
        return f;
    }
    class Person : INotifyPropertyChanged {
        string name; int age;
        public event PropertyChangedEventHandler PropertyChanged;
        public string Name { get { return name; } set { name = value; if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs("Name")); } }
        public int Age { get { return age; } set { age = value; if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs("Age")); } }
        public override string ToString() { return name + ":" + age; }
    }
    static BindingList<Person> People() {
        return new BindingList<Person> { new Person { Name = "Ann", Age = 30 }, new Person { Name = "Bob", Age = 25 }, new Person { Name = "Cy", Age = 41 } };
    }
    static string Log(Action<List<string>> body) { var l = new List<string>(); body(l); return string.Join(" ", l.ToArray()); }

    static void Main() {
        Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true });
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        dog = new Thread(() => { while (true) { Thread.Sleep(1000); var c = cur; if (c != null && Environment.TickCount - started > 30000) { Console.WriteLine(c + "\tHANG"); Environment.Exit(3); } } }) { IsBackground = true };
        dog.Start();
        Application.EnableVisualStyles();
        var t = new Thread(Run); t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join();
    }

    static void Run() {
        BindingCases(); TextCases(); ListCases(); TreeCases();
    }

    static void BindingCases() {
        Case("bs.position", () => { var b = new BindingSource(People(), null); b.MoveNext(); return b.Position + "/" + b.Count + "/" + ((Person)b.Current).Name; });
        Case("bs.movelast", () => { var b = new BindingSource(People(), null); b.MoveLast(); b.MoveNext(); return b.Position; });
        Case("bs.position.set.range", () => { var b = new BindingSource(People(), null); b.Position = 99; return b.Position; });
        Case("bs.position.set.neg", () => { var b = new BindingSource(People(), null); b.Position = -5; return b.Position; });
        Case("bs.sort", () => { var b = new BindingSource(People(), null); b.Sort = "Age"; return b.Sort + "|" + b.SupportsSorting + "|" + ((Person)b[0]).Name; });
        Case("bs.sort.bindinglist", () => { var b = new BindingSource(People(), null); return b.SupportsSorting + "|" + b.SupportsFiltering + "|" + b.SupportsSearching + "|" + b.SupportsAdvancedSorting; });
        Case("bs.find", () => { var b = new BindingSource(People(), null); return b.Find("Name", "Bob"); });
        Case("bs.find.missing", () => { var b = new BindingSource(People(), null); return b.Find("Name", "Zed"); });
        Case("bs.find.badprop", () => { var b = new BindingSource(People(), null); return b.Find("Nope", "Zed"); });
        Case("bs.filter", () => { var b = new BindingSource(People(), null); b.Filter = "Age > 26"; return b.Filter + "|" + b.Count; });
        Case("bs.addnew", () => { var b = new BindingSource(People(), null); var p = (Person)b.AddNew(); p.Name = "New"; b.EndEdit(); return b.Count + "|" + b.Position; });
        Case("bs.addnew.cancel", () => { var b = new BindingSource(People(), null); b.AddNew(); b.CancelEdit(); return b.Count; });
        Case("bs.removecurrent", () => { var b = new BindingSource(People(), null); b.MoveNext(); b.RemoveCurrent(); return b.Count + "|" + ((Person)b.Current).Name; });
        Case("bs.removecurrent.empty", () => { var b = new BindingSource(); b.RemoveCurrent(); return b.Count; });
        Case("bs.datamember", () => { var ds = new DataSet(); var dt = ds.Tables.Add("T"); dt.Columns.Add("a", typeof(int)); dt.Rows.Add(3); dt.Rows.Add(1); var b = new BindingSource(ds, "T"); b.Sort = "a"; return b.Count + "|" + b.Sort + "|" + ((DataRowView)b[0])["a"] + "|" + b.List.GetType().Name; });
        Case("bs.datamember.bad", () => { var ds = new DataSet(); var b = new BindingSource(ds, "Nope"); return b.Count; });
        Case("bs.datasource.type", () => { var b = new BindingSource(typeof(Person), null); return b.Count + "|" + b.List.GetType().Name + "|" + b.IsBindingSuspended; });
        Case("bs.datasource.null", () => { var b = new BindingSource(); return b.Count + "|" + b.List.GetType().Name + "|" + (b.Current == null); });
        Case("bs.events", () => Log(l => {
            var b = new BindingSource(People(), null);
            b.ListChanged += (s, e) => l.Add("LC:" + e.ListChangedType + ":" + e.NewIndex);
            b.CurrentChanged += (s, e) => l.Add("CC");
            b.PositionChanged += (s, e) => l.Add("PC");
            b.CurrentItemChanged += (s, e) => l.Add("CIC");
            b.MoveNext(); b.Add(new Person { Name = "X" }); b.RemoveAt(0); b.ResetBindings(false); b.Sort = "Age";
        }));
        Case("bs.suspend", () => { var b = new BindingSource(People(), null); b.SuspendBinding(); var r = b.IsBindingSuspended; b.ResumeBinding(); return r + "|" + b.IsBindingSuspended; });
        Case("bs.items.insert", () => { var b = new BindingSource(); b.Add(new Person { Name = "q" }); b.Add(new Person { Name = "r" }); b.Insert(0, new Person { Name = "z" }); return b.Count + "|" + b.IndexOf(b[2]) + "|" + b.List.GetType().Name; });
        Case("bs.add.wrongtype", () => { var b = new BindingSource(People(), null); b.Add("string"); return b.Count; });
        Case("bs.currencymanager", () => { var b = new BindingSource(People(), null); var cm = b.CurrencyManager; return cm.Count + "|" + cm.Position + "|" + cm.List.GetType().Name; });
        Case("bs.getitemproperties", () => { var b = new BindingSource(People(), null); return b.GetItemProperties(null).Cast<PropertyDescriptor>().Select(p => p.Name + ":" + p.PropertyType.Name).ToArray(); });
        Case("bs.bindinglist.events", () => Log(l => {
            var bl = People();
            bl.ListChanged += (s, e) => l.Add(e.ListChangedType + ":" + e.NewIndex + ":" + e.OldIndex + ":" + (e.PropertyDescriptor == null ? "-" : e.PropertyDescriptor.Name));
            bl[0].Name = "Zed"; bl.Add(new Person()); bl.RemoveAt(1); bl[0] = new Person { Name = "r" }; bl.Insert(0, new Person()); bl.ResetItem(0); bl.Clear();
        }));
        Case("bs.bindinglist.addnew", () => { var bl = new BindingList<Person>(); var p = bl.AddNew(); return bl.Count + "|" + (p != null) + "|" + bl.AllowNew + "|" + bl.AllowEdit + "|" + bl.AllowRemove + "|" + bl.RaiseListChangedEvents; });
        Case("bs.bindinglist.addnew.noctor", () => { var bl = new BindingList<string>(); bl.AddNew(); return bl.Count; });
        Case("bs.bindinglist.cancelnew", () => { var bl = new BindingList<Person>(); bl.AddNew(); bl.CancelNew(0); return bl.Count; });
        Case("bs.bindinglist.sort", () => { var bl = People(); IBindingList ib = bl; return ib.SupportsSorting + "|" + ib.SupportsSearching + "|" + ib.IsSorted + "|" + ib.SupportsChangeNotification; });
        Case("bs.bindinglist.sort.throw", () => { IBindingList ib = People(); ib.ApplySort(TypeDescriptor.GetProperties(typeof(Person))["Name"], ListSortDirection.Ascending); return 0; });

        Case("bind.textbox.basic", () => { var p = new Person { Name = "Ann" }; var tb = new TextBox(); tb.DataBindings.Add("Text", p, "Name"); var f = Shown(tb); var r = tb.Text; p.Name = "Zed"; Application.DoEvents(); r += "|" + tb.Text; tb.Text = "Typed"; tb.DataBindings[0].WriteValue(); r += "|" + p.Name; f.Dispose(); return r; });
        Case("bind.textbox.unshown", () => { var p = new Person { Name = "Ann" }; var tb = new TextBox(); tb.DataBindings.Add("Text", p, "Name"); return tb.Text + "|" + tb.IsHandleCreated + "|" + tb.DataBindings[0].IsBinding; });
        Case("bind.numeric", () => { var p = new Person { Age = 7 }; var n = new NumericUpDown(); n.DataBindings.Add("Value", p, "Age"); var f = Shown(n); n.Value = 12; n.DataBindings[0].WriteValue(); var r = p.Age + "|" + n.Value; f.Dispose(); return r; });
        Case("bind.format", () => { var p = new Person { Age = 7 }; var tb = new TextBox(); var b = tb.DataBindings.Add("Text", p, "Age", true, DataSourceUpdateMode.OnValidation, "", "D4"); var f = Shown(tb); var r = tb.Text; tb.Text = "0042"; b.WriteValue(); r += "|" + p.Age; f.Dispose(); return r; });
        Case("bind.parse.fail", () => { var p = new Person { Age = 7 }; var tb = new TextBox(); var b = tb.DataBindings.Add("Text", p, "Age", true); var f = Shown(tb); tb.Text = "abc"; string r = "none"; b.BindingComplete += (s, e) => r = e.BindingCompleteState + ":" + e.BindingCompleteContext + ":" + (e.Exception == null ? "-" : e.Exception.GetType().Name); b.WriteValue(); f.Dispose(); return r + "|" + p.Age; });
        Case("bind.formatevents", () => Log(l => { var p = new Person { Age = 7 }; var tb = new TextBox(); var b = new Binding("Text", p, "Age", true); b.Format += (s, e) => { l.Add("F:" + e.Value + ":" + e.DesiredType.Name); e.Value = "<" + e.Value + ">"; }; b.Parse += (s, e) => { l.Add("P:" + e.Value + ":" + e.DesiredType.Name); e.Value = 9; }; tb.DataBindings.Add(b); var f = Shown(tb); tb.Text = "x"; b.WriteValue(); l.Add("age=" + p.Age); l.Add("text=" + tb.Text); f.Dispose(); }));
        Case("bind.bad.property", () => { var tb = new TextBox(); tb.DataBindings.Add("Text", new Person(), "Nope"); return 0; });
        Case("bind.bad.control.property", () => { var tb = new TextBox(); tb.DataBindings.Add("Nope", new Person(), "Name"); return 0; });
        Case("bind.add.dup", () => { var tb = new TextBox(); var p = new Person(); tb.DataBindings.Add("Text", p, "Name"); tb.DataBindings.Add("Text", p, "Name"); return tb.DataBindings.Count; });
        Case("bind.list.combo", () => { var cb = new ComboBox(); cb.DisplayMember = "Name"; cb.ValueMember = "Age"; cb.DataSource = People(); var f = Shown(cb); cb.SelectedIndex = 1; var r = cb.Text + "|" + cb.SelectedValue + "|" + cb.SelectedItem + "|" + cb.Items.Count; f.Dispose(); return r; });
        Case("bind.list.combo.nodisplay", () => { var cb = new ComboBox(); cb.DataSource = People(); var f = Shown(cb); var r = cb.Text + "|" + cb.SelectedIndex; f.Dispose(); return r; });
        Case("bind.list.listbox", () => { var lb = new ListBox(); lb.DisplayMember = "Name"; lb.DataSource = People(); var f = Shown(lb); lb.SelectedIndex = 2; var r = lb.SelectedIndex + "|" + lb.Text + "|" + lb.GetItemText(lb.Items[0]) + "|" + lb.SelectedValue; f.Dispose(); return r; });
        Case("bind.list.items.readonly", () => { var lb = new ListBox(); lb.DataSource = People(); lb.Items.Add("x"); return lb.Items.Count; });
        Case("bind.bindingcontext", () => { var f = new Form(); var p = People(); var cm = (CurrencyManager)f.BindingContext[p]; cm.Position = 2; var cm2 = f.BindingContext[p]; return cm2.Position + "|" + ReferenceEquals(cm, cm2) + "|" + f.BindingContext.Contains(p) + "|" + f.BindingContext.Contains(new object()); });
        Case("bind.bindingcontext.property", () => { var f = new Form(); var pm = f.BindingContext[new Person { Name = "q" }]; return pm.GetType().Name + "|" + pm.Count; });
        Case("bind.currency.events", () => Log(l => { var f = new Form(); var cm = (CurrencyManager)f.BindingContext[People()]; cm.PositionChanged += (s, e) => l.Add("PC" + cm.Position); cm.CurrentChanged += (s, e) => l.Add("CC"); cm.ItemChanged += (s, e) => l.Add("IC" + e.Index); cm.ListChanged += (s, e) => l.Add("LC" + e.ListChangedType); cm.Position = 1; cm.AddNew(); cm.CancelCurrentEdit(); cm.RemoveAt(0); cm.Refresh(); }));
        Case("bind.currency.suspend", () => { var f = new Form(); var cm = (CurrencyManager)f.BindingContext[People()]; cm.SuspendBinding(); var r = cm.Position; cm.ResumeBinding(); return r + "|" + cm.Position; });
        Case("bind.datatable.text", () => { var dt = new DataTable(); dt.Columns.Add("a", typeof(string)); dt.Rows.Add("one"); dt.Rows.Add("two"); var tb = new TextBox(); tb.DataBindings.Add("Text", dt, "a"); var f = Shown(tb); f.BindingContext[dt].Position = 1; var r = tb.Text; f.Dispose(); return r; });
        Case("bind.datarowview.edit", () => { var dt = new DataTable(); dt.Columns.Add("a", typeof(string)); dt.Rows.Add("one"); var tb = new TextBox(); tb.DataBindings.Add("Text", dt, "a"); var f = Shown(tb); tb.Text = "edited"; f.BindingContext[dt].EndCurrentEdit(); var r = dt.Rows[0]["a"] + "|" + dt.Rows[0].RowState; f.Dispose(); return r; });
        Case("bind.checkbox", () => { var d = new DataTable(); d.Columns.Add("c", typeof(bool)); d.Rows.Add(true); var cb = new CheckBox(); cb.DataBindings.Add("Checked", d, "c"); var f = Shown(cb); var r = cb.Checked.ToString(); cb.Checked = false; f.BindingContext[d].EndCurrentEdit(); r += "|" + d.Rows[0]["c"]; f.Dispose(); return r; });
        Case("bind.enum.combo", () => { var cb = new ComboBox(); cb.DataSource = Enum.GetValues(typeof(DayOfWeek)); var f = Shown(cb); cb.SelectedItem = DayOfWeek.Friday; var r = cb.SelectedIndex + "|" + cb.Text; f.Dispose(); return r; });
        Case("bind.errorprovider", () => { var ep = new ErrorProvider(); var tb = new TextBox(); ep.SetError(tb, "bad"); var r = ep.GetError(tb) + "|" + ep.GetIconAlignment(tb) + "|" + ep.GetIconPadding(tb) + "|" + ep.BlinkStyle + "|" + ep.BlinkRate; ep.SetError(tb, ""); return r + "|" + ep.GetError(tb); });
    }

    static void TextCases() {
        Func<TextBox> mk = () => { var t = new TextBox(); return t; };
        Case("tb.text.default", () => { var t = mk(); return t.Text + "|" + t.TextLength + "|" + t.SelectionStart + "|" + t.SelectionLength + "|" + t.MaxLength + "|" + t.Multiline + "|" + t.Lines.Length + "|" + t.PreferredHeight; });
        Case("tb.append", () => { var t = mk(); t.AppendText("ab"); t.AppendText("cd"); return t.Text + "|" + t.SelectionStart; });
        Case("tb.select", () => { var t = mk(); t.Text = "hello world"; t.Select(2, 4); return t.SelectedText + "|" + t.SelectionStart + "|" + t.SelectionLength; });
        Case("tb.select.neg", () => { var t = mk(); t.Text = "hello"; t.Select(-1, 2); return t.SelectionStart; });
        Case("tb.select.over", () => { var t = mk(); t.Text = "hello"; t.Select(3, 100); return t.SelectionStart + "|" + t.SelectionLength; });
        Case("tb.selectedtext.set", () => { var t = mk(); t.Text = "hello world"; t.Select(0, 5); t.SelectedText = "bye"; return t.Text + "|" + t.SelectionStart + "|" + t.SelectionLength; });
        Case("tb.maxlength.set", () => { var t = mk(); t.MaxLength = 3; t.Text = "abcdef"; return t.Text; });
        Case("tb.maxlength.neg", () => { var t = mk(); t.MaxLength = -1; return t.MaxLength; });
        Case("tb.maxlength.append", () => { var t = mk(); t.MaxLength = 3; t.AppendText("abcdef"); return t.Text; });
        Case("tb.casing.upper", () => { var t = mk(); t.CharacterCasing = CharacterCasing.Upper; t.Text = "abc"; return t.Text; });
        Case("tb.casing.lower", () => { var t = mk(); t.Text = "ABC"; t.CharacterCasing = CharacterCasing.Lower; return t.Text; });
        Case("tb.password", () => { var t = mk(); t.PasswordChar = '*'; t.Text = "secret"; return t.Text + "|" + t.UseSystemPasswordChar + "|" + t.PasswordChar; });
        Case("tb.password.multiline", () => { var t = mk(); t.Multiline = true; t.PasswordChar = '*'; return t.PasswordChar + "|" + t.Multiline; });
        Case("tb.lines", () => { var t = mk(); t.Multiline = true; t.Text = "a\r\nb\nc\r\n"; return t.Lines + "|" + t.Lines.Length + "|" + t.Text.Length; });
        Case("tb.lines.set", () => { var t = mk(); t.Multiline = true; t.Lines = new[] { "x", "y" }; return t.Text; });
        Case("tb.text.newline", () => { var t = mk(); t.Multiline = true; t.Text = "a\nb"; var f = Shown(t); var r = t.Text.Length + "|" + t.Text.Replace("\r", "R").Replace("\n", "N"); f.Dispose(); return r; });
        Case("tb.text.newline.unshown", () => { var t = mk(); t.Multiline = true; t.Text = "a\nb"; return t.Text.Length; });
        Case("tb.lineindex", () => { var t = mk(); t.Multiline = true; t.Text = "ab\r\ncd\r\nef"; var f = Shown(t); var r = t.GetLineFromCharIndex(5) + "|" + t.GetFirstCharIndexFromLine(1) + "|" + t.GetFirstCharIndexOfCurrentLine() + "|" + t.GetFirstCharIndexFromLine(9) + "|" + t.GetLineFromCharIndex(99); f.Dispose(); return r; });
        Case("tb.undo", () => { var t = mk(); var f = Shown(t); t.Text = "abc"; t.Select(0, 1); t.SelectedText = "Z"; var r = t.CanUndo + "|" + t.Text; t.Undo(); r += "|" + t.Text + "|" + t.CanUndo; t.ClearUndo(); f.Dispose(); return r; });
        Case("tb.modified", () => { var t = mk(); var r = t.Modified.ToString(); t.Text = "x"; r += "|" + t.Modified; t.Modified = false; return r + "|" + t.Modified; });
        Case("tb.readonly.backcolor", () => { var t = mk(); var a = t.BackColor.ToArgb(); t.ReadOnly = true; var b = t.BackColor.ToArgb(); t.BackColor = Color.Red; t.ResetBackColor(); return (a == b) + "|" + t.BackColor.ToArgb().ToString("x8"); });
        Case("tb.textchanged.order", () => Log(l => { var t = mk(); t.TextChanged += (s, e) => l.Add("TC:" + t.Text); t.Validating += (s, e) => l.Add("V"); var f = Shown(t); t.Text = "a"; t.Text = "a"; t.Text = "b"; t.AppendText("c"); t.Clear(); f.Dispose(); }));
        Case("tb.autocomplete", () => { var t = mk(); t.AutoCompleteMode = AutoCompleteMode.Suggest; t.AutoCompleteSource = AutoCompleteSource.CustomSource; t.AutoCompleteCustomSource.AddRange(new[] { "a", "b" }); return t.AutoCompleteCustomSource.Count + "|" + t.AutoCompleteMode; });
        Case("tb.autocomplete.mismatch", () => { var t = mk(); t.AutoCompleteSource = AutoCompleteSource.ListItems; return 0; });
        Case("tb.wordwrap.scroll", () => { var t = mk(); t.Multiline = true; return t.WordWrap + "|" + t.ScrollBars + "|" + t.AcceptsReturn + "|" + t.AcceptsTab + "|" + t.WordWrap; });
        Case("tb.textalign", () => { var t = mk(); t.TextAlign = HorizontalAlignment.Center; return t.TextAlign + "|" + t.RightToLeft; });
        Case("tb.copy.paste", () => { var t = mk(); var f = Shown(t); t.Text = "hello"; t.SelectAll(); t.Copy(); t.Clear(); t.Paste(); var r = t.Text + "|" + Clipboard.GetText(); f.Dispose(); return r; });
        Case("tb.cut", () => { var t = mk(); var f = Shown(t); t.Text = "hello"; t.Select(1, 2); t.Cut(); var r = t.Text + "|" + Clipboard.GetText(); f.Dispose(); return r; });
        Case("tb.paste.multiline", () => { Clipboard.SetText("a\r\nb"); var t = mk(); var f = Shown(t); t.Paste(); var r = t.Text; f.Dispose(); return r; });
        Case("tb.preferredsize", () => { var t = mk(); t.Font = new Font("Arial", 10); return t.PreferredSize + "|" + t.GetPreferredSize(new Size(10, 10)) + "|" + t.PreferredHeight + "|" + t.Height; });
        Case("vs.enabled", () => Application.RenderWithVisualStyles + "|" + System.Windows.Forms.VisualStyles.VisualStyleRenderer.IsSupported + "|" + System.Windows.Forms.VisualStyles.VisualStyleInformation.IsEnabledByUser + "|" + Application.VisualStyleState);
        Case("tb.margins", () => { var t = mk(); t.Text = "hello"; var f = Shown(t); var r = SendMessage(t.Handle, 0xD4, IntPtr.Zero, IntPtr.Zero).ToInt32().ToString("x8") + "|" + t.ClientRectangle + "|" + t.Size + "|" + t.GetPositionFromCharIndex(1); f.Dispose(); return r; });
        Case("tb.raw", () => { var t = mk(); t.Text = "hello"; t.Font = new Font("Arial", 10); var f = Shown(t); var r = SendMessage(t.Handle, 0xE, IntPtr.Zero, IntPtr.Zero) + "|" + SendMessage(t.Handle, 0xD6, (IntPtr)1, IntPtr.Zero).ToInt32().ToString("x") + "|" + SendMessage(t.Handle, 0xD7, IntPtr.Zero, IntPtr.Zero) + "|" + t.Font.Name + "|" + t.Font.Size + "|" + t.Text + "|" + t.GetPositionFromCharIndex(1) + "|" + t.GetPositionFromCharIndex(2); f.Dispose(); return r; });
        Case("tb.getcharindex", () => { var t = mk(); t.Text = "hello"; t.Font = new Font("Arial", 10); var f = Shown(t); var r = t.GetCharIndexFromPosition(new Point(1000, 5)) + "|" + t.GetCharIndexFromPosition(new Point(0, 0)); f.Dispose(); return r; });
        Case("tb.positionfromchar", () => { var t = mk(); t.Text = "hello"; t.Font = new Font("Arial", 10); var f = Shown(t); var r = t.GetPositionFromCharIndex(0) + "|" + t.GetPositionFromCharIndex(5).Y; f.Dispose(); return r; });
        Case("tb.selectall.focus", () => { var t = mk(); t.Text = "abc"; var f = Shown(t); t.Focus(); var r = t.SelectionStart + "|" + t.SelectionLength + "|" + t.Focused; f.Dispose(); return r; });
        Case("tb.hidesel", () => { var t = mk(); t.Text = "abc"; t.SelectAll(); return t.HideSelection + "|" + t.SelectionLength; });
        Case("tb.tabstop.order", () => { var f = Shown(new TextBox { Name = "a", TabIndex = 2 }, new TextBox { Name = "b", TabIndex = 0 }, new Button { Name = "c", TabIndex = 1 }); var c = f.GetNextControl(null, true); var r = c.Name; c = f.GetNextControl(c, true); r += c.Name; c = f.GetNextControl(c, true); r += c.Name; c = f.GetNextControl(c, true); r += (c == null ? "-" : c.Name); f.Dispose(); return r; });

        Case("mtb.basic", () => { var m = new MaskedTextBox("(999) 000-0000"); m.Text = "1234567890"; return m.Text + "|" + m.MaskCompleted + "|" + m.MaskFull + "|" + m.TextLength + "|" + m.Mask; });
        Case("mtb.provider", () => { var p = new MaskedTextProvider("00/00/0000"); p.Add("12312020"); return p.ToString() + "|" + p.ToString(false) + "|" + p.AssignedEditPositionCount + "|" + p.EditPositionCount + "|" + p.MaskCompleted + "|" + p.Length; });
        Case("mtb.provider.reject", () => { var p = new MaskedTextProvider("000"); MaskedTextResultHint h; int pos; var ok = p.Add("1a2", out pos, out h); return ok + "|" + pos + "|" + h + "|" + p.ToString(); });
        Case("mtb.provider.insert", () => { var p = new MaskedTextProvider("LLL"); MaskedTextResultHint h; int pos; var ok = p.InsertAt("ab", 1, out pos, out h); return ok + "|" + pos + "|" + h + "|" + p.ToString() + "|" + p.ToString(true, true); });
        Case("mtb.provider.remove", () => { var p = new MaskedTextProvider("000-000"); p.Set("123456"); MaskedTextResultHint h; int pos; var ok = p.RemoveAt(1, 3, out pos, out h); return ok + "|" + pos + "|" + h + "|" + p.ToString(); });
        Case("mtb.provider.escape", () => { var p = new MaskedTextProvider("\\0000 &&AA .,:;$<>|"); p.Set("12ab"); return p.ToString(); });
        Case("mtb.provider.case", () => { var p = new MaskedTextProvider(">LL<LL|LL"); p.Set("abcdef"); return p.ToString(); });
        Case("mtb.provider.char.desc", () => { var p = new MaskedTextProvider("9A#?"); return "" + p.IsEditPosition(0) + p.IsAvailablePosition(0) + p.PasswordChar + p.PromptChar + p.IncludeLiterals + p.AllowPromptAsInput + p.ResetOnPrompt; });
        Case("mtb.provider.verify", () => { var p = new MaskedTextProvider("000"); MaskedTextResultHint h; int pos; var a = p.VerifyString("12", out pos, out h); var b = p.VerifyString("1234", out pos, out h); var c = p.VerifyChar('x', 0, out h); return a + "|" + b + "|" + c + "|" + h; });
        Case("mtb.provider.clone", () => { var p = new MaskedTextProvider("000", CultureInfo.GetCultureInfo("de-DE"), true, '_', '*', true); p.Add("12"); var q = (MaskedTextProvider)p.Clone(); return q.ToDisplayString() + "|" + q.Culture.Name + "|" + q.PasswordChar + "|" + q.PromptChar; });
        Case("mtb.provider.bad.mask", () => { var p = new MaskedTextProvider(""); return 0; });
        Case("mtb.provider.findpos", () => { var p = new MaskedTextProvider("00-00"); p.Add("12"); return p.FindEditPositionFrom(0, true) + "|" + p.FindAssignedEditPositionFrom(0, true) + "|" + p.FindUnassignedEditPositionFrom(0, true) + "|" + p.FindNonEditPositionFrom(0, true) + "|" + p.LastAssignedPosition + "|" + p.FindEditPositionInRange(0, 4, false); });
        Case("mtb.maskedtextbox.cut", () => { var m = new MaskedTextBox("00-00"); var f = Shown(m); m.Text = "1234"; m.Select(0, 2); m.SelectedText = "9"; var r = m.Text + "|" + m.SelectionStart; f.Dispose(); return r; });
        Case("mtb.typevalidation", () => { var m = new MaskedTextBox("00/00/0000"); m.ValidatingType = typeof(DateTime); var f = Shown(m); m.Text = "13/45/2020"; string r = "none"; m.TypeValidationCompleted += (s, e) => r = e.IsValidInput + ":" + e.Cancel + ":" + (e.Message ?? "null"); f.ValidateChildren(); f.Dispose(); return r; });
        Case("mtb.textmaskformat", () => { var m = new MaskedTextBox("00-00"); m.Text = "12"; return m.TextMaskFormat + "|" + m.Text + "|" + m.CutCopyMaskFormat + "|" + m.BeepOnError + "|" + m.AsciiOnly; });
        Case("mtb.mask.change.text", () => { var m = new MaskedTextBox("00-00"); m.Text = "1234"; m.Mask = "0000"; return m.Text; });
        Case("mtb.reject", () => Log(l => { var m = new MaskedTextBox("000"); m.MaskInputRejected += (s, e) => l.Add(e.RejectionHint + "@" + e.Position); m.Text = "1a"; var f = Shown(m); m.Text = "99"; m.Text = "a"; f.Dispose(); }));

        Case("rtb.basic", () => { var r = new RichTextBox(); r.Text = "hello world"; r.Select(0, 5); r.SelectionFont = new Font("Arial", 12, FontStyle.Bold); r.SelectionColor = Color.Red; var f = Shown(r); var s = r.Text + "|" + r.SelectedText + "|" + r.SelectionColor.ToArgb().ToString("x8") + "|" + r.SelectionFont.Bold + "|" + r.TextLength; f.Dispose(); return s; });
        Case("rtb.rtf", () => { var r = new RichTextBox(); r.Text = "abc"; var f = Shown(r); var s = r.Rtf.Substring(0, 6) + "|" + r.Rtf.Contains("abc"); r.Rtf = @"{\rtf1\ansi Hello \b bold\b0 }"; s += "|" + r.Text; f.Dispose(); return s; });
        Case("rtb.rtf.bad", () => { var r = new RichTextBox(); var f = Shown(r); try { r.Rtf = "not rtf"; return r.Text; } finally { f.Dispose(); } });
        Case("rtb.find", () => { var r = new RichTextBox(); r.Text = "one two one three"; var f = Shown(r); var s = r.Find("one") + "|" + r.Find("one", 1, RichTextBoxFinds.None) + "|" + r.Find("ONE", RichTextBoxFinds.MatchCase) + "|" + r.Find("two", RichTextBoxFinds.WholeWord) + "|" + r.Find(new[] { 'e', 'h' }) + "|" + r.Find("x") ; f.Dispose(); return s; });
        Case("rtb.find.badstart", () => { var r = new RichTextBox(); r.Text = "abc"; var f = Shown(r); try { return r.Find("a", 10, RichTextBoxFinds.None); } finally { f.Dispose(); } });
        Case("rtb.lines.indent", () => { var r = new RichTextBox(); r.Text = "a\nb"; var f = Shown(r); r.SelectAll(); r.SelectionIndent = 10; r.SelectionBullet = true; r.SelectionAlignment = HorizontalAlignment.Center; var s = r.SelectionIndent + "|" + r.SelectionBullet + "|" + r.SelectionAlignment + "|" + r.Lines.Length + "|" + r.Text.Length; f.Dispose(); return s; });
        Case("rtb.zoom", () => { var r = new RichTextBox(); var f = Shown(r); r.ZoomFactor = 2f; var s = r.ZoomFactor.ToString(); f.Dispose(); return s; });
        Case("rtb.zoom.bad", () => { var r = new RichTextBox(); r.ZoomFactor = 100f; return r.ZoomFactor; });
        Case("rtb.saveload", () => { var r = new RichTextBox(); r.Text = "persist"; var f = Shown(r); var ms = new MemoryStream(); r.SaveFile(ms, RichTextBoxStreamType.PlainText); var s = Encoding.ASCII.GetString(ms.ToArray()); ms = new MemoryStream(); r.SaveFile(ms, RichTextBoxStreamType.UnicodePlainText); s += "|" + ms.Length; ms = new MemoryStream(); r.SaveFile(ms, RichTextBoxStreamType.RichText); s += "|" + (ms.Length > 20); f.Dispose(); return s; });
        Case("rtb.loadfile.missing", () => { var r = new RichTextBox(); r.LoadFile("C:\\does\\not\\exist.rtf"); return 0; });
        Case("rtb.defaults", () => { var r = new RichTextBox(); return r.Multiline + "|" + r.ScrollBars + "|" + r.DetectUrls + "|" + r.AutoWordSelection + "|" + r.RightMargin + "|" + r.BulletIndent + "|" + r.MaxLength + "|" + r.EnableAutoDragDrop + "|" + r.ShowSelectionMargin + "|" + r.WordWrap + "|" + r.CanRedo + "|" + r.RedoActionName; });
        Case("rtb.maxlength", () => { var r = new RichTextBox(); return r.MaxLength; });
        Case("rtb.selectiontype", () => { var r = new RichTextBox(); r.Text = "abc"; var f = Shown(r); var s = r.SelectionType.ToString(); r.Select(0, 2); s += "|" + r.SelectionType; f.Dispose(); return s; });
        Case("rtb.links", () => { var r = new RichTextBox(); r.DetectUrls = true; var f = Shown(r); string l = "none"; r.LinkClicked += (s, e) => l = e.LinkText; r.Text = "see http://example.com/x now"; var s2 = r.Text + "|" + r.Find("http"); f.Dispose(); return s2; });
        Case("rtb.undo", () => { var r = new RichTextBox(); var f = Shown(r); r.AppendText("a"); var s = r.CanUndo + "|" + r.UndoActionName; r.Undo(); s += "|" + r.Text.Length + "|" + r.CanRedo + "|" + r.RedoActionName; f.Dispose(); return s; });
    }
    static void ListCases() { ListCases2(); }
    static void ListCases2() {
        Case("lb.items", () => { var l = new ListBox(); l.Items.AddRange(new object[] { "b", "a", "c" }); l.Sorted = true; return l.Items.Cast<object>().ToArray(); });
        Case("lb.sorted.insert", () => { var l = new ListBox { Sorted = true }; l.Items.Add("b"); l.Items.Add("a"); l.Items.Insert(0, "z"); return l.Items.Cast<object>().ToArray(); });
        Case("lb.select.single", () => { var l = new ListBox(); l.Items.AddRange(new object[] { "a", "b", "c" }); var f = Shown(l); l.SelectedIndex = 1; var r = l.SelectedItem + "|" + l.SelectedItems.Count + "|" + l.Text; l.SelectedIndex = -1; r += "|" + l.SelectedItem + "|" + l.SelectedIndex; f.Dispose(); return r; });
        Case("lb.select.bad", () => { var l = new ListBox(); l.Items.Add("a"); l.SelectedIndex = 5; return 0; });
        Case("lb.select.multi", () => { var l = new ListBox { SelectionMode = SelectionMode.MultiExtended }; l.Items.AddRange(new object[] { "a", "b", "c" }); var f = Shown(l); l.SetSelected(0, true); l.SetSelected(2, true); var r = l.SelectedItems.Count + "|" + string.Join(",", l.SelectedIndices.Cast<int>().Select(i => i.ToString()).ToArray()) + "|" + l.SelectedIndex; f.Dispose(); return r; });
        Case("lb.select.multi.single", () => { var l = new ListBox(); l.Items.Add("a"); l.SetSelected(0, true); return l.SelectedIndex; });
        Case("lb.select.none", () => { var l = new ListBox { SelectionMode = SelectionMode.None }; l.Items.Add("a"); l.SelectedIndex = 0; return l.SelectedIndex; });
        Case("lb.find", () => { var l = new ListBox(); l.Items.AddRange(new object[] { "apple", "Apricot", "banana" }); return l.FindString("ap") + "|" + l.FindStringExact("APPLE") + "|" + l.FindString("ap", 0) + "|" + l.FindString("zz") + "|" + l.FindString(""); });
        Case("lb.find.badindex", () => { var l = new ListBox(); l.Items.Add("a"); return l.FindString("a", 5); });
        Case("lb.itemheight", () => { var l = new ListBox(); l.Font = new Font("Arial", 10); var f = Shown(l); var r = l.ItemHeight + "|" + l.IntegralHeight + "|" + l.Height + "|" + l.PreferredHeight; f.Dispose(); return r; });
        Case("lb.indexfrompoint", () => { var l = new ListBox(); l.Items.AddRange(new object[] { "a", "b" }); var f = Shown(l); var r = l.IndexFromPoint(new Point(5, 2)) + "|" + l.IndexFromPoint(new Point(5, 200)) + "|" + l.GetItemRectangle(1).Y; f.Dispose(); return r; });
        Case("lb.remove", () => { var l = new ListBox(); l.Items.AddRange(new object[] { "a", "b" }); l.Items.Remove("zz"); l.Items.RemoveAt(0); return l.Items.Count; });
        Case("lb.removeat.bad", () => { var l = new ListBox(); l.Items.RemoveAt(0); return 0; });
        Case("lb.add.null", () => { var l = new ListBox(); l.Items.Add(null); return 0; });
        Case("lb.contains", () => { var l = new ListBox(); l.Items.Add("a"); return l.Items.Contains("a") + "|" + l.Items.IndexOf("a") + "|" + l.Items.IndexOf("b"); });
        Case("lb.item.set", () => { var l = new ListBox(); l.Items.Add("a"); l.Items[0] = "z"; return l.Items[0]; });
        Case("lb.item.get.bad", () => { var l = new ListBox(); return l.Items[0]; });
        Case("lb.selectedindexchanged", () => Log(l => { var b = new ListBox(); b.Items.AddRange(new object[] { "a", "b" }); b.SelectedIndexChanged += (s, e) => l.Add("SIC" + b.SelectedIndex); b.SelectedValueChanged += (s, e) => l.Add("SVC"); var f = Shown(b); b.SelectedIndex = 0; b.SelectedIndex = 0; b.SelectedIndex = 1; b.ClearSelected(); f.Dispose(); }));
        Case("lb.multicolumn", () => { var l = new ListBox { MultiColumn = true, ColumnWidth = 50 }; return l.ColumnWidth + "|" + l.MultiColumn + "|" + l.HorizontalExtent + "|" + l.UseTabStops + "|" + l.UseCustomTabOffsets; });
        Case("lb.topindex", () => { var l = new ListBox(); for (int i = 0; i < 50; i++) l.Items.Add(i); var f = Shown(l); l.TopIndex = 10; var r = l.TopIndex.ToString(); l.TopIndex = 999; r += "|" + l.TopIndex; f.Dispose(); return r; });
        Case("clb.basic", () => { var c = new CheckedListBox(); c.Items.Add("a", true); c.Items.Add("b", CheckState.Indeterminate); c.Items.Add("c"); var f = Shown(c); var r = c.CheckedItems.Count + "|" + c.CheckedIndices.Count + "|" + c.GetItemChecked(0) + "|" + c.GetItemCheckState(1) + "|" + c.GetItemChecked(1) + "|" + c.CheckOnClick; f.Dispose(); return r; });
        Case("clb.itemcheck", () => Log(l => { var c = new CheckedListBox(); c.Items.Add("a"); c.ItemCheck += (s, e) => l.Add(e.Index + ":" + e.CurrentValue + ">" + e.NewValue); var f = Shown(c); c.SetItemChecked(0, true); c.SetItemCheckState(0, CheckState.Indeterminate); c.SetItemChecked(0, false); f.Dispose(); }));
        Case("clb.selectionmode", () => { var c = new CheckedListBox(); c.SelectionMode = SelectionMode.MultiSimple; return 0; });
        Case("cb.basic", () => { var c = new ComboBox(); c.Items.AddRange(new object[] { "a", "b", "c" }); var f = Shown(c); c.SelectedIndex = 1; var r = c.Text + "|" + c.SelectedItem + "|" + c.DropDownStyle + "|" + c.DroppedDown + "|" + c.Height + "|" + c.ItemHeight; c.Text = "zz"; r += "|" + c.SelectedIndex + "|" + c.Text; c.Text = "c"; r += "|" + c.SelectedIndex; f.Dispose(); return r; });
        Case("cb.dropdownlist.text", () => { var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }; c.Items.AddRange(new object[] { "a", "b" }); var f = Shown(c); c.Text = "zz"; var r = c.SelectedIndex + "|" + c.Text.Length; c.Text = "b"; r += "|" + c.SelectedIndex; f.Dispose(); return r; });
        Case("cb.dropdownlist.height", () => { var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Arial", 10) }; var f = Shown(c); var r = c.Height.ToString(); c.Height = 100; r += "|" + c.Height; f.Dispose(); return r; });
        Case("cb.simple.height", () => { var c = new ComboBox { DropDownStyle = ComboBoxStyle.Simple, IntegralHeight = true }; var f = Shown(c); c.Height = 100; var r = c.Height + "|" + c.PreferredHeight; f.Dispose(); return r; });
        Case("cb.dropdown", () => { var c = new ComboBox(); c.Items.AddRange(new object[] { "a", "b" }); var f = Shown(c); c.DroppedDown = true; Application.DoEvents(); var r = c.DroppedDown + "|" + c.DropDownHeight + "|" + c.DropDownWidth + "|" + c.MaxDropDownItems; c.DroppedDown = false; f.Dispose(); return r; });
        Case("cb.dropdown.events", () => Log(l => { var c = new ComboBox(); c.Items.AddRange(new object[] { "a", "b" }); c.DropDown += (s, e) => l.Add("DD"); c.DropDownClosed += (s, e) => l.Add("DDC"); var f = Shown(c); c.DroppedDown = true; Application.DoEvents(); c.DroppedDown = false; Application.DoEvents(); f.Dispose(); }));
        Case("cb.selectionstart", () => { var c = new ComboBox(); var f = Shown(c); c.Text = "hello"; c.SelectionStart = 2; c.SelectionLength = 2; var r = c.SelectedText + "|" + c.SelectionStart; c.SelectAll(); r += "|" + c.SelectionLength; f.Dispose(); return r; });
        Case("cb.autocomplete", () => { var c = new ComboBox(); c.AutoCompleteMode = AutoCompleteMode.Append; c.AutoCompleteSource = AutoCompleteSource.ListItems; c.Items.Add("abc"); var f = Shown(c); var r = c.AutoCompleteMode + "|" + c.AutoCompleteSource; f.Dispose(); return r; });
        Case("cb.autocomplete.dropdownlist", () => { var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }; c.AutoCompleteMode = AutoCompleteMode.Append; c.AutoCompleteSource = AutoCompleteSource.CustomSource; var f = Shown(c); f.Dispose(); return 0; });
        Case("cb.findstring", () => { var c = new ComboBox(); c.Items.AddRange(new object[] { "x", "xy", "xyz" }); return c.FindString("xy") + "|" + c.FindStringExact("xy") + "|" + c.FindString("xy", 1) + "|" + c.FindString("q"); });
        Case("cb.selectedindex.events", () => Log(l => { var c = new ComboBox(); c.Items.AddRange(new object[] { "a", "b" }); c.SelectedIndexChanged += (s, e) => l.Add("SIC"); c.SelectionChangeCommitted += (s, e) => l.Add("SCC"); c.TextChanged += (s, e) => l.Add("TC"); c.TextUpdate += (s, e) => l.Add("TU"); var f = Shown(c); c.SelectedIndex = 1; c.Text = "q"; c.Items.Clear(); f.Dispose(); }));
        Case("cb.maxlength", () => { var c = new ComboBox { MaxLength = 2 }; var f = Shown(c); c.Text = "abcd"; var r = c.Text; f.Dispose(); return r; });
        Case("cb.items.owner", () => { var c = new ComboBox(); c.Items.Add(1); c.Items.Add(2.5); c.Items.Add(DayOfWeek.Monday); return c.Items.Count + "|" + c.GetItemText(c.Items[1]) + "|" + c.GetItemText(c.Items[2]); });
        Case("cb.preferredheight", () => { var c = new ComboBox { Font = new Font("Segoe UI", 9) }; return c.PreferredHeight + "|" + c.Height + "|" + c.ItemHeight; });
        Case("cb.flatstyle", () => { var c = new ComboBox { FlatStyle = FlatStyle.Flat }; var f = Shown(c); var r = c.Height + "|" + c.FlatStyle; f.Dispose(); return r; });
        Case("cb.displaymember.items", () => { var c = new ComboBox { DisplayMember = "Name" }; c.Items.Add(new Person { Name = "Q" }); return c.GetItemText(c.Items[0]); });
        Case("cb.format", () => { var c = new ComboBox { FormattingEnabled = true }; c.Format += (s, e) => e.Value = "[" + e.ListItem + "]"; c.Items.Add("a"); var f = Shown(c); c.SelectedIndex = 0; var r = c.Text + "|" + c.GetItemText(c.Items[0]); f.Dispose(); return r; });
    }

    static void TreeCases() {
        Func<TreeView> mk = () => { var t = new TreeView(); var a = t.Nodes.Add("a", "Alpha"); a.Nodes.Add("a1", "A1"); a.Nodes.Add("a2", "A2").Nodes.Add("a21", "A21"); t.Nodes.Add("b", "Beta"); return t; };
        Case("tv.paths", () => { var t = mk(); var n = t.Nodes[0].Nodes[1].Nodes[0]; return n.FullPath + "|" + n.Level + "|" + n.Index + "|" + n.Name + "|" + n.Text + "|" + n.Parent.Text + "|" + n.IsExpanded + "|" + n.TreeView.Nodes.Count; });
        Case("tv.path.separator", () => { var t = mk(); t.PathSeparator = "/"; return t.Nodes[0].Nodes[1].FullPath; });
        Case("tv.nextprev", () => { var t = mk(); var a2 = t.Nodes[0].Nodes[1]; return a2.NextNode + "|" + a2.PrevNode + "|" + a2.NextVisibleNode + "|" + a2.PrevVisibleNode + "|" + a2.FirstNode + "|" + a2.LastNode + "|" + t.Nodes[1].NextNode + "|" + t.Nodes[0].PrevNode; });
        Case("tv.visible.unshown", () => { var t = mk(); t.ExpandAll(); return t.Nodes[0].NextVisibleNode + "|" + t.GetNodeCount(true) + "|" + t.GetNodeCount(false) + "|" + t.VisibleCount; });
        Case("tv.expand", () => { var t = mk(); var f = Shown(t); t.Nodes[0].Expand(); var r = t.Nodes[0].IsExpanded + "|" + t.Nodes[0].Nodes[1].IsExpanded; t.ExpandAll(); r += "|" + t.Nodes[0].Nodes[1].IsExpanded + "|" + t.Nodes[0].Nodes[1].IsVisible + "|" + t.Nodes[1].IsVisible; t.CollapseAll(); r += "|" + t.Nodes[0].IsExpanded; f.Dispose(); return r; });
        Case("tv.expand.events", () => Log(l => { var t = mk(); t.BeforeExpand += (s, e) => l.Add("BE:" + e.Node.Text + ":" + e.Action); t.AfterExpand += (s, e) => l.Add("AE:" + e.Node.Text); t.BeforeCollapse += (s, e) => { l.Add("BC:" + e.Node.Text); }; t.AfterCollapse += (s, e) => l.Add("AC:" + e.Node.Text); var f = Shown(t); t.Nodes[0].Expand(); t.Nodes[0].Collapse(); t.Nodes[0].Toggle(); t.ExpandAll(); t.CollapseAll(); f.Dispose(); }));
        Case("tv.expand.cancel", () => { var t = mk(); t.BeforeExpand += (s, e) => e.Cancel = true; var f = Shown(t); t.Nodes[0].Expand(); var r = t.Nodes[0].IsExpanded; f.Dispose(); return r; });
        Case("tv.select.events", () => Log(l => { var t = mk(); t.BeforeSelect += (s, e) => l.Add("BS:" + e.Node.Text + ":" + e.Action); t.AfterSelect += (s, e) => l.Add("AS:" + e.Node.Text + ":" + e.Action); var f = Shown(t); t.SelectedNode = t.Nodes[1]; t.SelectedNode = t.Nodes[1]; t.SelectedNode = null; t.SelectedNode = t.Nodes[0].Nodes[0]; l.Add("exp=" + t.Nodes[0].IsExpanded); f.Dispose(); }));
        Case("tv.select.cancel", () => { var t = mk(); t.BeforeSelect += (s, e) => e.Cancel = true; var f = Shown(t); t.SelectedNode = t.Nodes[1]; var r = t.SelectedNode == null; f.Dispose(); return r; });
        Case("tv.check.events", () => Log(l => { var t = mk(); t.CheckBoxes = true; t.BeforeCheck += (s, e) => l.Add("BCh:" + e.Node.Text + ":" + e.Action); t.AfterCheck += (s, e) => l.Add("ACh:" + e.Node.Text + ":" + e.Action); var f = Shown(t); t.Nodes[0].Checked = true; t.Nodes[0].Checked = true; t.Nodes[0].Checked = false; f.Dispose(); }));
        Case("tv.check.nocheckbox", () => { var t = mk(); t.Nodes[0].Checked = true; return t.Nodes[0].Checked; });
        Case("tv.find", () => { var t = mk(); return t.Nodes.Find("a21", true).Length + "|" + t.Nodes.Find("a21", false).Length + "|" + t.Nodes.ContainsKey("b") + "|" + t.Nodes.IndexOfKey("b") + "|" + t.Nodes.IndexOfKey("zz") + "|" + t.Nodes.ContainsKey(""); });
        Case("tv.getnodeat", () => { var t = mk(); var f = Shown(t); var n = t.GetNodeAt(new Point(40, 3)); var r = (n == null ? "null" : n.Text) + "|" + t.Nodes[0].Bounds.X + "," + t.Nodes[0].Bounds.Y + "," + t.Nodes[0].Bounds.Height + "|" + t.ItemHeight + "|" + t.Indent; f.Dispose(); return r; });
        Case("tv.hittest", () => { var t = mk(); t.CheckBoxes = true; var f = Shown(t); var r = t.HitTest(new Point(300, 200)).Location + "|" + t.HitTest(new Point(2, 2)).Location + "|" + t.HitTest(new Point(30, 5)).Location + "|" + t.HitTest(new Point(60, 5)).Location; f.Dispose(); return r; });
        Case("tv.insert.remove", () => { var t = mk(); t.Nodes.Insert(1, "mid"); t.Nodes.RemoveAt(0); var n = t.Nodes[0]; t.Nodes.Remove(n); return t.Nodes.Count + "|" + t.Nodes[0].Text + "|" + t.Nodes[0].Index; });
        Case("tv.add.twice", () => { var t = mk(); var n = t.Nodes[0]; t.Nodes.Add(n); return t.Nodes.Count; });
        Case("tv.move.parent", () => { var t = mk(); var n = t.Nodes[0].Nodes[0]; t.Nodes[0].Nodes.Remove(n); t.Nodes[1].Nodes.Add(n); return n.FullPath + "|" + t.Nodes[0].Nodes.Count; });
        Case("tv.add.attached", () => { var t = mk(); var n = t.Nodes[0].Nodes[0]; t.Nodes[1].Nodes.Add(n); return t.Nodes[1].Nodes.Count; });
        Case("tv.clone", () => { var t = mk(); var c = (TreeNode)t.Nodes[0].Clone(); return c.Text + "|" + c.Nodes.Count + "|" + (c.TreeView == null) + "|" + c.GetNodeCount(true); });
        Case("tv.sort", () => { var t = new TreeView(); t.Nodes.Add("c"); t.Nodes.Add("a"); t.Nodes.Add("b"); t.Sorted = true; var r = string.Join("", t.Nodes.Cast<TreeNode>().Select(n => n.Text).ToArray()); t.Nodes.Add("0"); return r + "|" + t.Nodes[0].Text; });
        Case("tv.sorter", () => { var t = new TreeView(); t.Nodes.Add("c"); t.Nodes.Add("a"); t.TreeViewNodeSorter = new RevSorter(); return t.Nodes[0].Text; });
        Case("tv.label.edit", () => { var t = mk(); t.LabelEdit = true; var f = Shown(t); t.Nodes[0].BeginEdit(); Application.DoEvents(); var r = t.Nodes[0].IsEditing; t.Nodes[0].EndEdit(true); f.Dispose(); return r; });
        Case("tv.label.edit.off", () => { var t = mk(); var f = Shown(t); try { t.Nodes[0].BeginEdit(); return t.Nodes[0].IsEditing; } finally { f.Dispose(); } });
        Case("tv.imageindex", () => { var t = mk(); var il = new ImageList(); il.Images.Add(new Bitmap(16, 16)); il.Images.Add(new Bitmap(16, 16)); t.ImageList = il; t.Nodes[0].ImageIndex = 1; t.Nodes[0].SelectedImageIndex = 1; var r = t.Nodes[0].ImageIndex + "|" + t.Nodes[0].SelectedImageIndex + "|" + t.Nodes[1].ImageIndex + "|" + t.ImageIndex + "|" + t.Nodes[0].ImageKey + "|" + t.Nodes[1].StateImageIndex; t.Nodes[0].ImageIndex = 9; r += "|" + t.Nodes[0].ImageIndex; return r; });
        Case("tv.imagekey", () => { var t = mk(); var il = new ImageList(); il.Images.Add("k1", new Bitmap(16, 16)); t.ImageList = il; t.Nodes[0].ImageKey = "k1"; return t.Nodes[0].ImageIndex + "|" + t.Nodes[0].ImageKey + "|" + t.Nodes[0].ImageIndex; });
        Case("tv.defaults", () => { var t = new TreeView(); return t.ItemHeight + "|" + t.Indent + "|" + t.ShowLines + "|" + t.ShowPlusMinus + "|" + t.ShowRootLines + "|" + t.FullRowSelect + "|" + t.HotTracking + "|" + t.Scrollable + "|" + t.HideSelection + "|" + t.BorderStyle + "|" + t.LineColor.ToArgb().ToString("x8") + "|" + t.BackColor.Name + "|" + t.PathSeparator; });
        Case("tv.bounds.collapsed", () => { var t = mk(); var f = Shown(t); var b = t.Nodes[0].Nodes[0].Bounds; var r = b.ToString(); t.ExpandAll(); r += "|" + t.Nodes[0].Nodes[0].Bounds + "|" + t.Nodes[1].Bounds; f.Dispose(); return r; });
        Case("tv.topnode", () => { var t = mk(); for (int i = 0; i < 30; i++) t.Nodes.Add("n" + i); var f = Shown(t); t.TopNode = t.Nodes[10]; var r = t.TopNode.Text + "|" + t.VisibleCount; t.Nodes[40].EnsureVisible(); r += "|" + t.TopNode.Text + "|" + t.Nodes[40].IsVisible; f.Dispose(); return r; });
        Case("tv.tostring", () => { var t = mk(); return t.Nodes[0].ToString() + "|" + t.ToString() + "|" + t.Nodes.ToString(); });
        Case("tv.tag.color", () => { var t = mk(); var n = t.Nodes[0]; n.Tag = 5; n.ForeColor = Color.Red; n.NodeFont = new Font("Arial", 9, FontStyle.Bold); n.BackColor = Color.Blue; return n.Tag + "|" + n.ForeColor.Name + "|" + n.NodeFont.Bold + "|" + n.BackColor.Name + "|" + t.Nodes[1].ForeColor.IsEmpty + "|" + t.Nodes[1].NodeFont; });
        Case("tv.node.text.null", () => { var n = new TreeNode(null); return n.Text.Length + "|" + n.Name; });
        Case("tv.node.index.bad", () => { var t = mk(); return t.Nodes[5]; });
        Case("tv.node.removed.selected", () => { var t = mk(); var f = Shown(t); t.SelectedNode = t.Nodes[1]; t.Nodes.RemoveAt(1); var r = t.SelectedNode == null ? "null" : t.SelectedNode.Text; f.Dispose(); return r; });
        Case("tv.getnodecount", () => { var t = mk(); return t.GetNodeCount(true) + "|" + t.Nodes[0].GetNodeCount(true) + "|" + t.Nodes[0].GetNodeCount(false); });
        Case("tv.contextmenu.tooltip", () => { var t = mk(); t.ShowNodeToolTips = true; t.Nodes[0].ToolTipText = "tip"; return t.Nodes[0].ToolTipText + "|" + t.ShowNodeToolTips; });
        Case("tv.drag.events", () => { var t = new TreeView { AllowDrop = true }; return t.AllowDrop; });
        Case("tv.treenodecollection.copy", () => { var t = mk(); var arr = new TreeNode[2]; t.Nodes.CopyTo(arr, 0); return arr[0].Text + arr[1].Text + "|" + t.Nodes.IsReadOnly + "|" + t.Nodes.Contains(arr[0]) + "|" + t.Nodes.IndexOf(arr[1]); });
        Case("tv.addrange", () => { var t = new TreeView(); t.Nodes.AddRange(new[] { new TreeNode("x"), new TreeNode("y") }); return t.Nodes.Count + "|" + t.Nodes[1].Index + "|" + t.Nodes[1].Name.Length; });
        Case("tv.binary.nodes.serialize", () => { var t = mk(); var bf = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter(); var ms = new MemoryStream(); bf.Serialize(ms, t.Nodes[0]); ms.Position = 0; var n = (TreeNode)bf.Deserialize(ms); return n.Text + "|" + n.Nodes.Count + "|" + n.Nodes[1].Nodes.Count; });
    }
    class RevSorter : IComparer { public int Compare(object a, object b) { return string.CompareOrdinal(((TreeNode)b).Text, ((TreeNode)a).Text); } }

}
