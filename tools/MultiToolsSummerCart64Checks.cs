// Multi Tools SummerCart64 - jogos marcados em "Meus jogos".
//
// Cada jogo da lista tem uma caixa de marcar, e a caixa "Todos" marca (ou desmarca) todos os
// jogos que estão na lista. "Buscar vídeos online" baixa direto os vídeos dos jogos marcados.
// O "Descanso de tela" funciona igual: "Remover marcadas" apaga as imagens marcadas.
// Em "Metadados", "Buscar metadados online" grava direto os metadados dos jogos marcados.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

internal sealed partial class MainForm
{
    // Pelo caminho da ROM: a marcação continua ao buscar, filtrar ou atualizar a lista.
    private readonly HashSet<string> checkedRoms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private CheckBox gameAllCheck;
    private bool checkSync;          // true enquanto a própria ferramenta muda as caixas
    private bool listDoubleClick;    // clique duplo abre a pasta; não deve marcar/desmarcar
    private bool checkUiQueued;

    // Quando a lista aparece pela primeira vez, o Windows avisa "marcado/desmarcado" de cada item
    // enquanto a lista ainda está sendo montada (nessa hora os itens podem vir nulos). Por isso a
    // contagem é refeita depois, fora do evento.
    private void QueueCheckUi()
    {
        if (checkUiQueued || !IsHandleCreated) return;
        checkUiQueued = true;
        BeginInvoke((MethodInvoker)delegate { checkUiQueued = false; UpdateCheckUi(); UpdateShotCheckUi(); UpdateMetaCheckUi(); });
    }

    private Control BuildAllGamesCheck()
    {
        gameAllCheck = new CheckBox();
        gameAllCheck.Text = L.T("Todos");
        gameAllCheck.AutoSize = true;
        gameAllCheck.AutoCheck = false;   // o clique é tratado abaixo (marcado/parcial/desmarcado)
        gameAllCheck.ForeColor = Theme.Text;
        gameAllCheck.Margin = new Padding(4, 5, 12, 0);
        gameAllCheck.Click += delegate { ToggleAllGames(); };
        linkTips.SetToolTip(gameAllCheck, L.T("Marca ou desmarca todos os jogos da lista."));
        return gameAllCheck;
    }

    private void WireGameChecks()
    {
        gameList.CheckBoxes = true;
        gameList.MouseDown += delegate(object s, MouseEventArgs e) { listDoubleClick = e.Clicks > 1; };
        gameList.ItemCheck += delegate(object s, ItemCheckEventArgs e)
        {
            if (checkSync) return;
            ListViewItem item = e.Index >= 0 && e.Index < gameList.Items.Count ? gameList.Items[e.Index] : null;
            if (item == null) return;
            GameEntry g = item.Tag as GameEntry;
            // ROM ilegível não tem vídeo para baixar; clique duplo serve para abrir a pasta.
            if (listDoubleClick || g == null || g.Info == null) e.NewValue = e.CurrentValue;
            listDoubleClick = false;
        };
        gameList.ItemChecked += delegate(object s, ItemCheckedEventArgs e)
        {
            if (checkSync || e.Item == null) return;
            GameEntry g = e.Item.Tag as GameEntry;
            if (g == null || g.Info == null) return;
            if (e.Item.Checked) checkedRoms.Add(g.RomPath); else checkedRoms.Remove(g.RomPath);
            QueueCheckUi();
        };
    }

    private bool IsGameChecked(GameEntry g)
    {
        return g != null && g.Info != null && checkedRoms.Contains(g.RomPath);
    }

    // Jogos marcados que ainda estão no cartão, na ordem da lista de jogos.
    private List<GameEntry> CheckedGames()
    {
        List<GameEntry> list = new List<GameEntry>();
        foreach (GameEntry g in games) if (IsGameChecked(g)) list.Add(g);
        return list;
    }

    private void ToggleAllGames()
    {
        bool all = gameAllCheck.CheckState == CheckState.Checked;
        checkSync = true;
        gameList.BeginUpdate();
        foreach (ListViewItem item in gameList.Items)
        {
            GameEntry g = item != null ? item.Tag as GameEntry : null;
            if (g == null || g.Info == null) continue;
            item.Checked = !all;
            if (!all) checkedRoms.Add(g.RomPath); else checkedRoms.Remove(g.RomPath);
        }
        gameList.EndUpdate();
        checkSync = false;
        UpdateCheckUi();
    }

    // "Todos" marcado, parcial ou desmarcado conforme a lista, e o botão com quantos estão marcados.
    private void UpdateCheckUi()
    {
        if (gameAllCheck == null) return;
        int shown = 0, marked = 0;
        foreach (ListViewItem item in gameList.Items)
        {
            GameEntry g = item != null ? item.Tag as GameEntry : null;
            if (g == null || g.Info == null) continue;
            shown++;
            if (IsGameChecked(g)) marked++;
        }
        gameAllCheck.CheckState = shown > 0 && marked == shown ? CheckState.Checked : marked > 0 ? CheckState.Indeterminate : CheckState.Unchecked;
        gameAllCheck.Enabled = shown > 0;
        UpdateOnlineButton();
    }

    private void UpdateOnlineButton()
    {
        if (gameOnlineButton == null) return;
        int n = CheckedGames().Count;
        gameOnlineButton.Text = n > 0 ? L.F("Buscar vídeos online ({0})", n) : L.T("Buscar vídeos online");
        gameOnlineButton.Enabled = !running && SdReady && n > 0;
        linkTips.SetToolTip(gameOnlineButton, n > 0
            ? L.T("Baixa do GitHub do projeto o vídeo de cada jogo marcado, converte e grava no cartão.")
            : L.T("Marque os jogos na lista (ou \"Todos\") para baixar os vídeos deles."));
    }

    // ----- baixar os vídeos dos jogos marcados ----------------------------------------

    private void DownloadVideosForChecked()
    {
        if (running) { Warn(L.T("Espere a tarefa atual terminar (ou cancele-a)."), null); return; }
        if (!SdReady) { Warn(L.T("O cartão SD não está acessível. Confira o cartão no topo da janela."), sdCombo); return; }
        List<GameEntry> targets = CheckedGames();
        if (targets.Count == 0) { Warn(L.T("Marque os jogos na lista (ou \"Todos\") para baixar os vídeos deles."), gameList); return; }
        WithOnlineVideos(false, delegate(List<OnlineVideo> list)
        {
            if (running) return;
            List<KeyValuePair<GameEntry, string>> matches = new List<KeyValuePair<GameEntry, string>>();
            List<string> missing = new List<string>();
            int replace = 0;
            foreach (GameEntry g in targets)
            {
                OnlineVideo v = OnlineCatalog.BestMatch(g, list);
                if (v == null) { missing.Add(g.Name); continue; }
                matches.Add(new KeyValuePair<GameEntry, string>(g, v.Url));
                if (g.HasVideo) replace++;
            }
            if (matches.Count == 0)
            {
                Warn(L.F(targets.Count == 1 ? "O jogo marcado não tem vídeo online." : "Nenhum dos {0} jogos marcados tem vídeo online.", targets.Count) +
                    "\n\n" + OnlineCatalog.PageUrl, null);
                return;
            }
            // Só pergunta quando um vídeo que já está no cartão vai ser trocado.
            if (replace > 0 && !Confirm(L.F(replace == 1
                    ? "{0} dos jogos marcados já tem vídeo, que será substituído pelo do GitHub. Continuar?"
                    : "{0} dos jogos marcados já têm vídeo, que será substituído pelo do GitHub. Continuar?", replace))) return;
            foreach (string name in missing) EnqueueLog(L.T("  Sem vídeo online: ") + name);
            RunBatch(matches, missing);
        });
    }

    // ----- Descanso de tela: imagens marcadas -------------------------------------------

    // Pelo caminho do arquivo .scimg: a marcação continua ao atualizar a lista.
    private readonly HashSet<string> checkedShots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private CheckBox shotAllCheck;
    private bool shotSync;
    private bool shotDoubleClick;

    private Control BuildAllShotsCheck()
    {
        shotAllCheck = new CheckBox();
        shotAllCheck.Text = L.T("Todos");
        shotAllCheck.AutoSize = true;
        shotAllCheck.AutoCheck = false;
        shotAllCheck.ForeColor = Theme.Text;
        shotAllCheck.Margin = new Padding(4, 9, 12, 0);
        shotAllCheck.Click += delegate { ToggleAllShots(); };
        linkTips.SetToolTip(shotAllCheck, L.T("Marca ou desmarca todas as imagens da lista."));
        return shotAllCheck;
    }

    private void WireShotChecks()
    {
        shotList.CheckBoxes = true;
        shotList.MouseDown += delegate(object s, MouseEventArgs e) { shotDoubleClick = e.Clicks > 1; };
        shotList.ItemCheck += delegate(object s, ItemCheckEventArgs e)
        {
            if (shotSync) return;
            // Clique duplo abre a imagem; não deve marcar/desmarcar.
            if (shotDoubleClick) e.NewValue = e.CurrentValue;
            shotDoubleClick = false;
        };
        shotList.ItemChecked += delegate(object s, ItemCheckedEventArgs e)
        {
            if (shotSync || e.Item == null) return;
            string f = e.Item.Tag as string;
            if (f == null) return;
            if (e.Item.Checked) checkedShots.Add(f); else checkedShots.Remove(f);
            QueueCheckUi();
        };
    }

    // Imagens marcadas que ainda estão na lista, na ordem da lista.
    private List<string> CheckedShots()
    {
        List<string> list = new List<string>();
        foreach (ListViewItem item in shotList.Items)
        {
            string f = item != null ? item.Tag as string : null;
            if (f != null && checkedShots.Contains(f)) list.Add(f);
        }
        return list;
    }

    private void ToggleAllShots()
    {
        bool all = shotAllCheck.CheckState == CheckState.Checked;
        shotSync = true;
        shotList.BeginUpdate();
        foreach (ListViewItem item in shotList.Items)
        {
            string f = item != null ? item.Tag as string : null;
            if (f == null) continue;
            item.Checked = !all;
            if (!all) checkedShots.Add(f); else checkedShots.Remove(f);
        }
        shotList.EndUpdate();
        shotSync = false;
        UpdateShotCheckUi();
    }

    private void UpdateShotCheckUi()
    {
        if (shotAllCheck == null) return;
        int shown = shotList.Items.Count, marked = CheckedShots().Count;
        shotAllCheck.CheckState = shown > 0 && marked == shown ? CheckState.Checked : marked > 0 ? CheckState.Indeterminate : CheckState.Unchecked;
        shotAllCheck.Enabled = shown > 0;
        UpdateShotRemoveButton();
    }

    // "Remover marcadas (N)" com imagens marcadas; sem nenhuma, "Remover selecionadas".
    private void UpdateShotRemoveButton()
    {
        if (shotRemove == null) return;
        int n = CheckedShots().Count;
        shotRemove.Text = n > 0 ? L.F("Remover marcadas ({0})", n) : L.T("Remover selecionadas");
        shotRemove.Enabled = !running && (n > 0 || shotList.SelectedItems.Count > 0);
    }

    // ----- Metadados: jogos marcados --------------------------------------------------

    // Separado dos jogos marcados em "Meus jogos": cada página tem a sua marcação.
    private readonly HashSet<string> metaCheckedRoms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private CheckBox metaAllCheck;
    private bool metaSync;
    private bool metaDoubleClick;

    private Control BuildAllMetaCheck()
    {
        metaAllCheck = new CheckBox();
        metaAllCheck.Text = L.T("Todos");
        metaAllCheck.AutoSize = true;
        metaAllCheck.AutoCheck = false;
        metaAllCheck.ForeColor = Theme.Text;
        metaAllCheck.Margin = new Padding(4, 5, 12, 0);
        metaAllCheck.Click += delegate { ToggleAllMeta(); };
        linkTips.SetToolTip(metaAllCheck, L.T("Marca ou desmarca todos os jogos da lista."));
        return metaAllCheck;
    }

    private void WireMetaChecks()
    {
        metaList.CheckBoxes = true;
        metaList.MouseDown += delegate(object s, MouseEventArgs e) { metaDoubleClick = e.Clicks > 1; };
        metaList.ItemCheck += delegate(object s, ItemCheckEventArgs e)
        {
            if (metaSync) return;
            ListViewItem item = e.Index >= 0 && e.Index < metaList.Items.Count ? metaList.Items[e.Index] : null;
            if (item == null) return;
            // Só dá para marcar jogo com código de ROM que tenha metadados online.
            if (metaDoubleClick || !CanFetchOnline(item.Tag as GameEntry)) e.NewValue = e.CurrentValue;
            metaDoubleClick = false;
        };
        metaList.ItemChecked += delegate(object s, ItemCheckedEventArgs e)
        {
            if (metaSync || e.Item == null) return;
            GameEntry g = e.Item.Tag as GameEntry;
            if (!CanFetchOnline(g)) return;
            if (e.Item.Checked) metaCheckedRoms.Add(g.RomPath); else metaCheckedRoms.Remove(g.RomPath);
            QueueCheckUi();
        };
    }

    private bool IsMetaChecked(GameEntry g)
    {
        return CanFetchOnline(g) && metaCheckedRoms.Contains(g.RomPath);
    }

    private List<GameEntry> CheckedMetaGames()
    {
        List<GameEntry> list = new List<GameEntry>();
        foreach (GameEntry g in games) if (IsMetaChecked(g)) list.Add(g);
        return list;
    }

    private void ToggleAllMeta()
    {
        bool all = metaAllCheck.CheckState == CheckState.Checked;
        metaSync = true;
        metaList.BeginUpdate();
        foreach (ListViewItem item in metaList.Items)
        {
            GameEntry g = item != null ? item.Tag as GameEntry : null;
            if (!CanFetchOnline(g)) continue;
            item.Checked = !all;
            if (!all) metaCheckedRoms.Add(g.RomPath); else metaCheckedRoms.Remove(g.RomPath);
        }
        metaList.EndUpdate();
        metaSync = false;
        UpdateMetaCheckUi();
    }

    private void UpdateMetaCheckUi()
    {
        if (metaAllCheck == null) return;
        int shown = 0, marked = 0;
        foreach (ListViewItem item in metaList.Items)
        {
            GameEntry g = item != null ? item.Tag as GameEntry : null;
            if (!CanFetchOnline(g)) continue;
            shown++;
            if (IsMetaChecked(g)) marked++;
        }
        metaAllCheck.CheckState = shown > 0 && marked == shown ? CheckState.Checked : marked > 0 ? CheckState.Indeterminate : CheckState.Unchecked;
        metaAllCheck.Enabled = shown > 0;
        UpdateMetaOnlineButtons();
    }

    // Grava direto no cartão os metadados online dos jogos marcados (sem janela de seleção).
    private void DownloadMetaForChecked()
    {
        if (running) { Warn(L.T("Espere a tarefa atual terminar (ou cancele-a)."), null); return; }
        if (!SdReady) { Warn(L.T("O cartão SD não está acessível. Confira o cartão no topo da janela."), sdCombo); return; }
        List<GameEntry> targets = CheckedMetaGames();
        if (targets.Count == 0) { Warn(L.T("Marque os jogos na lista (ou \"Todos\") para buscar os metadados deles."), metaList); return; }
        if (!ConfirmLeaveMeta()) return;
        int replace = 0;
        List<KeyValuePair<GameEntry, string>> chosen = new List<KeyValuePair<GameEntry, string>>();
        foreach (GameEntry g in targets)
        {
            chosen.Add(new KeyValuePair<GameEntry, string>(g, g.Code));
            if (g.HasMeta) replace++;
        }
        // Só pergunta quando metadados que já estão no cartão vão ser trocados.
        if (replace > 0 && !Confirm(L.F(replace == 1
                ? "{0} dos jogos marcados já tem metadados. Os campos que vierem do GitHub substituem os do cartão. Continuar?"
                : "{0} dos jogos marcados já têm metadados. Os campos que vierem do GitHub substituem os do cartão. Continuar?", replace))) return;
        RunOnlineMetaBatch(chosen, OnlineMeta.Language);
    }
}
