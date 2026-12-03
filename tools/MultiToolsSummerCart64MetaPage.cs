// Multi Tools SummerCart64 - página "Metadados": edita o metadata.ini de cada jogo.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

internal sealed partial class MainForm
{
    private sealed class AgeItem
    {
        public readonly string Value, Text;
        public AgeItem(string value, string text) { Value = value; Text = text; }
        public override string ToString() { return Text; }
    }

    private Panel metaView;
    private ListView metaList;
    private TextBox metaSearch;
    private ComboBox metaFilter;
    private Label metaSummary, metaEmpty;
    private Label mTitle, mSub, mPath, mNote, mShortCount;
    private TextBox mName, mAuthor, mDate, mWebsite, mLicense, mShort, mLong;
    private ComboBox mAge;
    private Button mSave, mRevert, mOpenFolder;
    private readonly List<Control> mInputs = new List<Control>();
    private GameEntry metaGame;
    private GameMeta metaFile;
    private string metaLoadedSnapshot = "";
    private string metaLongLoaded = "";
    private bool metaLoading, metaSelectPending, metaSelecting;

    // ----- layout ----------------------------------------------------------------

    private void BuildMetaPage()
    {
        metaView = NewView("metadados");

        TableLayoutPanel header = new TableLayoutPanel();
        header.Dock = DockStyle.Top;
        header.AutoSize = true;
        header.ColumnCount = 1;
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        header.Padding = new Padding(0, 0, 0, 10);

        FlowLayoutPanel titleRow = new FlowLayoutPanel();
        titleRow.AutoSize = true;
        titleRow.WrapContents = false;
        titleRow.Margin = new Padding(0);
        Label title = MakeLabel(Theme.Text, Theme.TitleFont, new Padding(0, 0, 12, 0));
        title.Text = L.T("Metadados dos jogos");
        metaSummary = MakeLabel(Theme.Muted, null, new Padding(0, 9, 0, 0));
        titleRow.Controls.Add(title);
        titleRow.Controls.Add(metaSummary);
        header.Controls.Add(titleRow);

        Label intro = MakeLabel(Theme.Muted, null, new Padding(0, 2, 0, 0));
        intro.MaximumSize = new Size(900, 0);
        intro.Text = L.T("Nome, autor, data de lançamento, classificação e descrições de cada jogo. Ficam no arquivo metadata.ini do jogo, que o menu do N64 mostra na tela do jogo.");
        header.Controls.Add(intro);

        FlowLayoutPanel tools = new FlowLayoutPanel();
        tools.AutoSize = true;
        tools.WrapContents = true;
        tools.Dock = DockStyle.Fill;
        tools.Margin = new Padding(0, 6, 0, 0);
        tools.Controls.Add(BuildAllMetaCheck());
        metaSearch = new TextBox();
        metaSearch.Width = 220;
        metaSearch.Margin = new Padding(0, 3, 8, 0);
        Theme.SetCue(metaSearch, L.T("Buscar por nome ou código"));
        metaSearch.TextChanged += delegate { RefreshMetaList(); };
        tools.Controls.Add(metaSearch);
        metaFilter = new ComboBox();
        metaFilter.DropDownStyle = ComboBoxStyle.DropDownList;
        metaFilter.Width = 180;
        metaFilter.Margin = new Padding(0, 3, 8, 0);
        metaFilter.Items.AddRange(new object[] { L.T("Todos os jogos"), L.T("Com metadados"), L.T("Sem metadados") });
        metaFilter.SelectedIndex = 0;
        metaFilter.SelectedIndexChanged += delegate { RefreshMetaList(); };
        tools.Controls.Add(metaFilter);
        tools.Controls.Add(BuildMetaOnlineAllButton());
        header.Controls.Add(tools);

        metaList = new ListView();
        metaList.View = View.Details;
        metaList.FullRowSelect = true;
        metaList.HideSelection = false;
        metaList.MultiSelect = false;
        metaList.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        metaList.Dock = DockStyle.Fill;
        metaList.BorderStyle = BorderStyle.FixedSingle;
        metaList.Columns.Add(L.T("Jogo"), 220);
        metaList.Columns.Add(L.T("Código"), 62);
        metaList.Columns.Add(L.T("Metadados"), 80, HorizontalAlignment.Center);
        for (int c = 1; c < metaList.Columns.Count; c++)
        {
            int need = TextRenderer.MeasureText(metaList.Columns[c].Text, metaList.Font).Width + 14;
            if (metaList.Columns[c].Width < need) metaList.Columns[c].Width = need;
        }
        metaList.Resize += delegate
        {
            int others = 0;
            for (int i = 1; i < metaList.Columns.Count; i++) others += metaList.Columns[i].Width;
            int w = Math.Max(110, metaList.Width - 4 - SystemInformation.VerticalScrollBarWidth - others);
            if (metaList.Columns[0].Width != w) metaList.Columns[0].Width = w;
        };
        metaList.SelectedIndexChanged += delegate
        {
            if (metaSelecting || metaSelectPending) return;
            metaSelectPending = true;
            BeginInvoke((MethodInvoker)delegate { metaSelectPending = false; OnMetaSelected(); });
        };
        WireMetaChecks();

        metaEmpty = new Label();
        metaEmpty.Dock = DockStyle.Fill;
        metaEmpty.TextAlign = ContentAlignment.MiddleCenter;
        metaEmpty.BackColor = Color.White;
        metaEmpty.ForeColor = Theme.Muted;
        metaEmpty.BorderStyle = BorderStyle.FixedSingle;
        metaEmpty.Visible = false;

        Panel listHost = new Panel();
        listHost.Dock = DockStyle.Fill;
        listHost.Controls.Add(metaList);
        listHost.Controls.Add(metaEmpty);
        metaEmpty.BringToFront();

        Panel spacer = new Panel();
        spacer.Dock = DockStyle.Right;
        spacer.Width = 14;

        metaView.Controls.Add(listHost);
        metaView.Controls.Add(spacer);
        metaView.Controls.Add(BuildMetaEditor());
        metaView.Controls.Add(header);
        ShowMeta(null);
    }

    private Panel BuildMetaEditor()
    {
        // Campos rolam; os botões ficam fixos embaixo, sempre à vista.
        Panel details = new Panel();
        details.Dock = DockStyle.Right;
        details.Width = 470;
        details.BackColor = Color.White;

        Panel scroller = new Panel();
        scroller.Dock = DockStyle.Fill;
        scroller.AutoScroll = true;
        scroller.Padding = new Padding(16, 14, 12, 12);

        TableLayoutPanel d = new TableLayoutPanel();
        d.Dock = DockStyle.Top;
        d.AutoSize = true;
        d.ColumnCount = 1;
        scroller.Controls.Add(d);

        TableLayoutPanel bar = new TableLayoutPanel();
        bar.Dock = DockStyle.Bottom;
        bar.AutoSize = true;
        bar.ColumnCount = 1;
        bar.Padding = new Padding(16, 10, 12, 10);
        bar.BackColor = Color.FromArgb(246, 247, 249);
        details.Controls.Add(scroller);
        details.Controls.Add(bar);

        const int full = 410;
        mTitle = MakeLabel(Theme.Text, new Font("Segoe UI Semibold", 13f), new Padding(0, 0, 0, 2));
        mTitle.MaximumSize = new Size(full, 0);
        d.Controls.Add(mTitle);
        mSub = MakeLabel(Theme.Muted, null, new Padding(0, 0, 0, 2));
        mSub.MaximumSize = new Size(full, 0);
        d.Controls.Add(mSub);
        mNote = MakeLabel(Theme.Error, null, new Padding(0, 4, 0, 0));
        mNote.MaximumSize = new Size(full, 0);
        d.Controls.Add(mNote);

        mName = MetaField(d, L.T("Nome do jogo"), null, full, 0);
        mAuthor = MetaField(d, L.T("Autor (desenvolvedora, editora...)"), null, full, 0);
        mDate = MetaField(d, L.T("Data de lançamento"), L.T("Formato AAAA-MM-DD, por exemplo 1997-08-25. Sem o dia, use AAAA-MM ou só AAAA."), 140, 0);
        Theme.SetCue(mDate, L.T("AAAA-MM-DD"));

        Label ageLabel = MakeLabel(Theme.Text, null, new Padding(0, 10, 0, 2));
        ageLabel.Text = L.T("Classificação etária");
        d.Controls.Add(ageLabel);
        mAge = new ComboBox();
        mAge.DropDownStyle = ComboBoxStyle.DropDownList;
        mAge.Width = 260;
        mAge.Margin = new Padding(0);
        mAge.SelectedIndexChanged += delegate { OnMetaEdited(); };
        d.Controls.Add(mAge);
        mInputs.Add(mAge);

        mWebsite = MetaField(d, L.T("Site"), null, full, 0);
        mLicense = MetaField(d, L.T("Licença open source (código SPDX)"),
            L.T("Só para jogos open source (homebrew), por exemplo MIT ou GPL-3.0. Nos jogos comerciais, deixe vazio."), 200, 0);

        mShort = MetaField(d, L.T("Descrição curta"), null, full, 52);
        mShort.MaxLength = GameMeta.ShortDescMax;
        mShort.AcceptsReturn = false;
        mShortCount = MakeLabel(Theme.Muted, null, new Padding(0, 2, 0, 0));
        mShortCount.MaximumSize = new Size(full, 0);
        d.Controls.Add(mShortCount);

        mLong = MetaField(d, L.T("Descrição longa"), L.T("Gravada no arquivo description.txt, na mesma pasta. O menu do N64 ainda não mostra este texto; ele fica guardado para outros programas."), full, 120);
        mLong.AcceptsReturn = true;

        Label hint = MakeLabel(Theme.Muted, null, new Padding(0, 14, 0, 0));
        hint.MaximumSize = new Size(full, 0);
        hint.Text = L.T("No N64: a descrição curta aparece na tela do jogo; classificação, data, autor, site e licença aparecem em \"Info extra\" (botão L ou Z).");
        d.Controls.Add(hint);

        FlowLayoutPanel buttons = new FlowLayoutPanel();
        buttons.AutoSize = true;
        buttons.WrapContents = true;
        buttons.MaximumSize = new Size(full + 10, 0);
        buttons.Margin = new Padding(0);
        mSave = Theme.PrimaryButton(L.T("Salvar"));
        mSave.Margin = new Padding(0, 0, 8, 6);
        mSave.Click += delegate { SaveMeta(); };
        mRevert = Theme.SmallButton(L.T("Desfazer alterações"));
        mRevert.Margin = new Padding(0, 4, 8, 6);
        mRevert.Click += delegate { if (metaGame != null) ShowMeta(metaGame); };
        mOpenFolder = Theme.SmallButton(L.T("Abrir pasta"));
        mOpenFolder.Margin = new Padding(0, 4, 0, 6);
        mOpenFolder.Click += delegate
        {
            if (metaFile == null) return;
            if (File.Exists(metaFile.Path)) OpenInExplorer(metaFile.Path);
            else OpenInExplorer(Path.GetDirectoryName(metaFile.Path));
        };
        buttons.Controls.Add(mSave);
        buttons.Controls.Add(BuildMetaOnlineButton());
        buttons.Controls.Add(mRevert);
        buttons.Controls.Add(mOpenFolder);
        bar.Controls.Add(buttons);

        mPath = MakeLabel(Theme.Muted, null, new Padding(0, 0, 0, 0));
        mPath.MaximumSize = new Size(full, 0);
        bar.Controls.Add(mPath);
        return details;
    }

    private TextBox MetaField(TableLayoutPanel d, string label, string hint, int width, int multilineHeight)
    {
        Label l = MakeLabel(Theme.Text, null, new Padding(0, 10, 0, 2));
        l.Text = label;
        d.Controls.Add(l);
        TextBox t = new TextBox();
        t.Width = width;
        t.Margin = new Padding(0);
        if (multilineHeight > 0)
        {
            t.Multiline = true;
            t.WordWrap = true;
            t.ScrollBars = ScrollBars.Vertical;
            t.Height = multilineHeight;
        }
        t.TextChanged += delegate { OnMetaEdited(); };
        d.Controls.Add(t);
        mInputs.Add(t);
        if (hint != null)
        {
            Label h = MakeLabel(Theme.Muted, null, new Padding(0, 2, 0, 0));
            h.MaximumSize = new Size(410, 0);
            h.Text = hint;
            d.Controls.Add(h);
        }
        return t;
    }

    // ----- lista -----------------------------------------------------------------

    private bool MetaPassesFilter(GameEntry g)
    {
        string q = metaSearch.Text.Trim();
        if (q.Length > 0 &&
            g.Name.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) < 0 &&
            g.Code.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
            (g.Info == null || g.Info.Title.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0))
            return false;
        if (metaFilter.SelectedIndex == 1) return g.HasMeta;
        if (metaFilter.SelectedIndex == 2) return !g.HasMeta;
        return true;
    }

    private void RefreshMetaList()
    {
        if (metaList == null) return;
        // Depois de uma nova leitura do cartão os objetos mudam: segue o mesmo jogo pelo caminho da ROM.
        if (metaGame != null && !games.Contains(metaGame))
        {
            GameEntry same = null;
            foreach (GameEntry g in games)
            {
                if (String.Equals(g.RomPath, metaGame.RomPath, StringComparison.OrdinalIgnoreCase)) { same = g; break; }
            }
            if (same != null) metaGame = same;
        }

        metaSelecting = true;
        metaList.BeginUpdate();
        metaList.Items.Clear();
        foreach (GameEntry g in games)
        {
            if (!MetaPassesFilter(g)) continue;
            ListViewItem item = new ListViewItem(g.Name);
            item.UseItemStyleForSubItems = false;
            item.Tag = g;
            item.SubItems.Add("");
            item.SubItems.Add("");
            UpdateMetaItem(item, g);
            metaSync = true;
            item.Checked = IsMetaChecked(g);
            metaList.Items.Add(item);
            metaSync = false;
            if (g == metaGame) { item.Selected = true; item.Focused = true; }
        }
        metaList.EndUpdate();
        if (metaList.SelectedItems.Count > 0) metaList.SelectedItems[0].EnsureVisible();
        metaSelecting = false;

        UpdateMetaSummary();
        string empty = null;
        if (!SdReady) empty = L.T("Escolha o cartão SD no topo da janela para ver os seus jogos.");
        else if (scanning) empty = L.T("Procurando jogos no cartão...");
        else if (games.Count == 0) empty = L.T("Nenhuma ROM (.z64, .n64, .v64) foi encontrada neste cartão.");
        else if (metaList.Items.Count == 0) empty = L.T("Nenhum jogo corresponde à busca ou ao filtro.");
        metaEmpty.Text = empty ?? "";
        metaEmpty.Visible = empty != null;
        UpdateMetaCheckUi();
        if (metaGame != null && !games.Contains(metaGame)) ShowMeta(null);
    }

    private void UpdateMetaSummary()
    {
        int with = 0;
        foreach (GameEntry g in games) if (g.HasMeta) with++;
        metaSummary.Text = scanning || games.Count == 0 ? "" :
            L.F(games.Count == 1 ? "{0} jogo no cartão  ·  {1} com metadados" : "{0} jogos no cartão  ·  {1} com metadados", games.Count, with);
    }

    private void UpdateMetaItem(ListViewItem item, GameEntry g)
    {
        item.Text = g.Name;
        item.SubItems[1].Text = g.Code;
        item.SubItems[1].ForeColor = Theme.Muted;
        SetMark(item.SubItems[2], g.HasMeta);
        item.ForeColor = g.Info == null ? Theme.Muted : Theme.Text;
    }

    private void UpdateMetaItemFor(GameEntry g)
    {
        if (metaList == null) return;
        foreach (ListViewItem item in metaList.Items)
        {
            if (item.Tag == g) { UpdateMetaItem(item, g); break; }
        }
        UpdateMetaSummary();
    }

    private void OnMetaSelected()
    {
        GameEntry g = metaList.SelectedItems.Count > 0 ? (GameEntry)metaList.SelectedItems[0].Tag : null;
        if (g == metaGame || g == null) return;
        if (!ConfirmLeaveMeta())
        {
            // Volta a seleção para o jogo que está sendo editado.
            metaSelecting = true;
            foreach (ListViewItem item in metaList.Items) item.Selected = item.Tag == metaGame;
            metaSelecting = false;
            return;
        }
        ShowMeta(g);
    }

    // Abre a página já no jogo escolhido (menu do botão direito em "Meus jogos").
    private void EditMetaFor(GameEntry g)
    {
        if (g == null) return;
        ShowPage("metadados");
        if (g != metaGame && !ConfirmLeaveMeta()) return;
        metaSearch.Text = "";
        metaFilter.SelectedIndex = 0;
        ShowMeta(g);
        RefreshMetaList();
    }

    // ----- editor ----------------------------------------------------------------

    private void ShowMeta(GameEntry g)
    {
        metaLoading = true;
        metaGame = g;
        metaFile = null;
        metaLongLoaded = "";
        mNote.Text = "";
        mPath.Text = "";
        foreach (Control c in mInputs) if (c is TextBox) c.Text = "";
        Theme.UpdateCue(mName, "");
        FillAgeItems("");

        if (g == null)
        {
            mTitle.Text = L.T("Nenhum jogo selecionado");
            mSub.Text = L.T("Escolha um jogo na lista para editar os metadados.");
        }
        else
        {
            mTitle.Text = g.Name;
            mSub.Text = g.Info != null ? L.T("Código: ") + g.Code + "  ·  " + g.Info.Title : "";
            if (g.Info == null)
            {
                mNote.Text = L.T("Não foi possível ler esta ROM: ") + g.Error;
            }
            else if (g.MetaIsZip)
            {
                mNote.Text = L.F("Este jogo usa o arquivo {0}, ao lado da ROM, que o menu lê antes do metadata.ini. Ele é um .zip e não pode ser editado aqui.", Path.GetFileName(g.MetaPath));
            }
            else if (g.MetaPath == null)
            {
                mNote.Text = L.F("O código desta ROM ({0}) não pode virar nome de pasta, então não dá para criar o metadata.ini dela.", g.Code);
            }
            else
            {
                try
                {
                    metaFile = GameMeta.Load(g.MetaPath);
                    mName.Text = metaFile.Get("name");
                    mAuthor.Text = metaFile.Get("author");
                    mDate.Text = metaFile.Get("release-date");
                    mWebsite.Text = metaFile.Get("website");
                    mLicense.Text = metaFile.Get("osi-license");
                    mShort.Text = metaFile.Get("short-desc");
                    FillAgeItems(metaFile.Get("age-rating"));
                    string longPath = metaFile.LongDescPath();
                    if (File.Exists(longPath))
                    {
                        string t = File.ReadAllText(longPath, new UTF8Encoding(false)).TrimStart('﻿');
                        metaLongLoaded = t.Replace("\r\n", "\n").Replace('\r', '\n').TrimEnd();
                        mLong.Text = metaLongLoaded.Replace("\n", "\r\n");
                    }
                    Theme.UpdateCue(mName, g.Info.Title);
                    mPath.Text = metaFile.Exists
                        ? L.T("Arquivo: ") + metaFile.Path
                        : L.T("Este jogo ainda não tem metadata.ini. Ao salvar, ele será criado em: ") + metaFile.Path;
                }
                catch (Exception ex)
                {
                    metaFile = null;
                    mNote.Text = L.T("Não foi possível ler o metadata.ini: ") + ex.Message;
                }
            }
        }
        foreach (Control c in mInputs) c.Enabled = metaFile != null;
        mNote.Visible = mNote.Text.Length > 0;
        metaLoadedSnapshot = MetaSnapshot();
        metaLoading = false;
        UpdateShortCount();
        UpdateMetaButtons();
    }

    private void FillAgeItems(string current)
    {
        mAge.Items.Clear();
        mAge.Items.Add(new AgeItem("", L.T("Não informada")));
        mAge.Items.Add(new AgeItem("1", L.T("Livre (todas as idades)")));
        mAge.Items.Add(new AgeItem("10", L.T("10 anos ou mais")));
        mAge.Items.Add(new AgeItem("13", L.T("13 anos ou mais (adolescente)")));
        mAge.Items.Add(new AgeItem("17", L.T("17 anos ou mais (maduro)")));
        mAge.Items.Add(new AgeItem("18", L.T("18 anos ou mais (adulto)")));
        current = (current ?? "").Trim();
        int index = 0;
        for (int i = 0; i < mAge.Items.Count; i++)
        {
            if (((AgeItem)mAge.Items[i]).Value == current) index = i;
        }
        if (current.Length > 0 && index == 0)
        {
            int n;
            string text = current == "0" ? L.T("Não informada (0)")
                : Int32.TryParse(current, out n) ? L.F("{0} anos ou mais", n)
                : current;
            mAge.Items.Add(new AgeItem(current, text));
            index = mAge.Items.Count - 1;
        }
        mAge.SelectedIndex = index;
    }

    private string AgeValue()
    {
        AgeItem a = mAge.SelectedItem as AgeItem;
        return a != null ? a.Value : "";
    }

    private string LongText()
    {
        return mLong.Text.Replace("\r\n", "\n").Replace('\r', '\n').TrimEnd();
    }

    private string MetaSnapshot()
    {
        return String.Join("\u0001", new string[] {
            mName.Text, mAuthor.Text, mDate.Text, mWebsite.Text, mLicense.Text, mShort.Text, AgeValue(), LongText() });
    }

    private bool MetaDirty
    {
        get { return metaFile != null && MetaSnapshot() != metaLoadedSnapshot; }
    }

    private void OnMetaEdited()
    {
        if (metaLoading) return;
        if (mShort.Text.IndexOf('\n') >= 0 || mShort.Text.IndexOf('\r') >= 0)
        {
            int caret = mShort.SelectionStart;
            mShort.Text = mShort.Text.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
            mShort.SelectionStart = Math.Min(caret, mShort.Text.Length);
            return;
        }
        UpdateShortCount();
        UpdateMetaButtons();
    }

    private void UpdateShortCount()
    {
        int n = mShort.Text.Length;
        mShortCount.Text = L.F("{0} de {1} caracteres. Aparece na tela do jogo no menu do N64.", n, GameMeta.ShortDescMax);
        mShortCount.ForeColor = n > GameMeta.ShortDescMax ? Theme.Error : Theme.Muted;
    }

    private void UpdateMetaButtons()
    {
        bool dirty = MetaDirty;
        mSave.Enabled = dirty;
        mRevert.Enabled = dirty;
        mOpenFolder.Enabled = metaFile != null && (File.Exists(metaFile.Path) || Directory.Exists(Path.GetDirectoryName(metaFile.Path)));
        UpdateMetaOnlineButtons();
    }

    // true = pode seguir (salvou, descartou ou não havia nada); false = o usuário cancelou.
    private bool ConfirmLeaveMeta()
    {
        if (!MetaDirty) return true;
        DialogResult r = MessageBox.Show(this, L.F("Salvar as alterações nos metadados de \"{0}\"?", metaGame.Name), Text,
            MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        if (r == DialogResult.Cancel) return false;
        if (r == DialogResult.Yes) return SaveMeta();
        return true;
    }

    private bool SaveMeta()
    {
        if (metaFile == null || metaGame == null) return true;
        string date = mDate.Text.Trim();
        if (date.Length > 0 && !GameMeta.IsValidDate(date))
        {
            Warn(L.T("A data de lançamento precisa estar no formato AAAA-MM-DD (ou AAAA-MM, ou AAAA), por exemplo 1997-08-25."), mDate);
            return false;
        }
        if (mShort.Text.Trim().Length > GameMeta.ShortDescMax)
        {
            Warn(L.F("A descrição curta pode ter até {0} caracteres.", GameMeta.ShortDescMax), mShort);
            return false;
        }
        TextBox[] single = { mName, mAuthor, mWebsite, mLicense, mShort };
        foreach (TextBox t in single)
        {
            if (GameMeta.Utf8Bytes(t.Text.Trim()) > GameMeta.MaxValueBytes)
            {
                Warn(L.T("Este texto é longo demais para o menu do N64 (no máximo 255 bytes; letras com acento contam 2)."), t);
                return false;
            }
        }
        if (!SdReady) { Warn(L.T("O cartão SD não está acessível. Confira o cartão no topo da janela."), sdCombo); return false; }

        GameEntry g = metaGame;
        try
        {
            string longPath = metaFile.LongDescPath();
            metaFile.Set("name", mName.Text.Trim());
            metaFile.Set("author", mAuthor.Text.Trim());
            metaFile.Set("release-date", date);
            metaFile.Set("osi-license", mLicense.Text.Trim());
            metaFile.Set("website", mWebsite.Text.Trim());
            metaFile.Set("age-rating", AgeValue());
            metaFile.Set("short-desc", mShort.Text.Trim());
            string longText = LongText();
            if (longText.Length > 0)
            {
                GameMeta.WriteText(longPath, longText + "\n");
                metaFile.Set("long-desc", Path.GetFileName(longPath));
            }
            else
            {
                if (metaLongLoaded.Length > 0 && File.Exists(longPath))
                {
                    File.Delete(longPath);
                    EnqueueLog(L.T("Apagado: ") + longPath);
                }
                metaFile.Set("long-desc", "");
            }
            metaFile.Save();
            EnqueueLog(L.T("Metadados gravados: ") + metaFile.Path);
            if (longText.Length > 0) EnqueueLog(L.T("Descrição longa gravada: ") + longPath);
            SetStatus(L.F("Metadados de {0} gravados.", g.Name), Theme.Success);
        }
        catch (Exception ex)
        {
            // Os campos ficam como estão, para tentar de novo.
            Warn(L.T("Não foi possível gravar os metadados: ") + ex.Message, null);
            return false;
        }
        try { GameLibrary.UpdateMedia(g, SdRoot); } catch (Exception) { }
        RefreshGame(g);
        UpdateMetaItemFor(g);
        ShowMeta(g);
        return true;
    }
}
