using System.Diagnostics;
using System.Text;
using BelgeDogrula.Core.Models;
using BelgeDogrula.Core.Services;
using BelgeDogrula.Desktop.Controls;
using Microsoft.Web.WebView2.WinForms;

namespace BelgeDogrula.Desktop;

public sealed class MainForm : Form
{
    private readonly GibPackageManager _packageManager;
    private readonly DocumentValidationOrchestrator _orchestrator;
    private readonly HtmlPreviewService _htmlPreviewService;

    private bool _isDark;
    private ThemePalette _palette;

    // Shell layout
    private Panel _sidebar = null!;
    private Panel _sidebarDivider = null!;
    private Panel _brandIconBox = null!;
    private Label _lblBrandName = null!;
    private Label _lblBrandSub = null!;
    private ModernButton _btnNavValidate = null!;
    private ModernButton _btnNavCustomXslt = null!;
    private RoundedCard _pkgStatusCard = null!;
    private Label _lblPkgStatusTitle = null!;
    private Label _lblPkgStatusDetail = null!;
    private RoundedCard _privacyCard = null!;
    private Label _lblPrivacyTitle = null!;
    private Label _lblPrivacyDesc = null!;
    private ModernButton _btnThemeToggle = null!;

    private Panel _mainHost = null!;
    private Panel _pageHeader = null!;
    private Label _lblPageTitle = null!;
    private Label _lblPageSubtitle = null!;

    // Mode 1: Validate & Envelope
    private Panel _validatePanel = null!;
    private RoundedCard _uploadCard = null!;
    private DropZoneCard _dropZone = null!;
    private OptionChip _chkSchema = null!;
    private OptionChip _chkSchematron = null!;
    private OptionChip _chkSignature = null!;
    private OptionChip _chkPreview = null!;
    private ModernButton _btnClearFile = null!;
    private ModernButton _btnValidate = null!;
    private ProgressBar _progressValidate = null!;

    private RoundedCard _envelopeCard = null!;
    private Label _lblEnvelopeTitle = null!;
    private Label _lblEnvelopeMeta = null!;
    private ComboBox _cmbEnvelopeDocs = null!;
    private ModernButton _btnSaveSelectedXml = null!;
    private ModernButton _btnExtractAllXml = null!;

    private RoundedCard _resultsCard = null!;
    private Panel _docHeaderBar = null!;
    private Label _lblDocTypeBadge = null!;
    private Label _lblDocFileName = null!;
    private Label _lblProcessingTime = null!;
    private ModernTabBar _tabBar = null!;
    private Panel _tabContentHost = null!;
    private Panel[] _tabPages = null!;

    // Tab 0: Summary
    private Panel _summaryCardsPanel = null!;
    private RoundedCard _cardSchema = null!;
    private Label _lblCardSchemaTitle = null!, _lblCardSchemaVal = null!, _lblCardSchemaSub = null!;
    private RoundedCard _cardSchematron = null!;
    private Label _lblCardSchematronTitle = null!, _lblCardSchematronVal = null!, _lblCardSchematronSub = null!;
    private RoundedCard _cardSignature = null!;
    private Label _lblCardSigTitle = null!, _lblCardSigVal = null!, _lblCardSigSub = null!;
    private DataGridView _gridSummaryMeta = null!;
    private ModernButton _btnCopyUuid = null!;
    private ModernButton _btnSaveDocXml = null!;

    // Tab 1 & 2: Issues
    private RoundedCard _schemaPassBanner = null!;
    private Label _lblSchemaPass = null!;
    private DataGridView _gridSchemaIssues = null!;
    private RoundedCard _schematronPassBanner = null!;
    private Label _lblSchematronPass = null!;
    private DataGridView _gridSchematronIssues = null!;

    // Tab 3: Signature
    private ListBox _lstSigChecks = null!;
    private DataGridView _gridCertDetails = null!;
    private ModernButton _btnCopyThumbprint = null!;

    // Tab 4: XML
    private RichTextBox _rtbXml = null!;

    // Tab 5: Preview
    private Label _lblPreviewSource = null!;
    private ModernButton _btnSavePreviewHtml = null!;
    private ModernButton _btnOpenPreviewBrowser = null!;
    private WebView2 _webPreview = null!;
    private bool _webPreviewReady;

    // Mode 2: Custom XML + XSLT
    private Panel _customXsltPanel = null!;
    private RoundedCard _customTopCard = null!;
    private DropZoneCard _customXmlDrop = null!;
    private DropZoneCard _customXsltDrop = null!;
    private ModernButton _btnClearCustom = null!;
    private ModernButton _btnRenderCustom = null!;
    private RoundedCard _customResultCard = null!;
    private Label _lblCustomResultInfo = null!;
    private ModernButton _btnSaveCustomHtml = null!;
    private ModernButton _btnOpenCustomBrowser = null!;
    private WebView2 _webCustomPreview = null!;
    private bool _webCustomPreviewReady;

    // State
    private string? _selectedFilePath;
    private ValidationResponse? _currentResponse;
    private DocumentValidationResult? _currentDoc;
    private string? _customXmlPath;
    private string? _customXsltPath;
    private string? _lastCustomHtml;
    private readonly List<(int StartIndex, int Length)> _xmlLineRanges = [];

    public MainForm(
        GibPackageManager packageManager,
        DocumentValidationOrchestrator orchestrator,
        HtmlPreviewService htmlPreviewService)
    {
        _packageManager = packageManager;
        _orchestrator = orchestrator;
        _htmlPreviewService = htmlPreviewService;

        _isDark = ThemeManager.IsSystemDarkMode();
        _palette = ThemeManager.GetPalette(_isDark);

        InitializeLayout();
        ApplyTheme();

        Shown += async (_, _) => await InitializeAsync();
    }

    private void InitializeLayout()
    {
        Text = "BelgeDoğrula Desktop — GİB UBL-TR e-Belge Doğrulama";
        Size = new Size(1340, 880);
        MinimumSize = new Size(1100, 740);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 9.5f);

        _sidebar = BuildSidebar();
        _sidebarDivider = new Panel { Dock = DockStyle.Left, Width = 1 };

        _mainHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 18, 24, 20) };

        _pageHeader = new Panel { Dock = DockStyle.Top, Height = 58 };
        _lblPageTitle = new Label
        {
            Text = "GİB e-Belge Doğrulama ve Zarf Ayrıştırma",
            Location = new Point(0, 0),
            AutoSize = true,
            Font = new Font("Segoe UI", 16f, FontStyle.Bold)
        };
        _lblPageSubtitle = new Label
        {
            Text = "UBL-TR XML belgelerinizi veya zarf (.zip / SBDH .xml) dosyalarınızı yükleyerek XSD, Şematron ve e-İmza kontrollerini yapın.",
            Location = new Point(0, 32),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5f)
        };
        _pageHeader.Controls.AddRange([_lblPageTitle, _lblPageSubtitle]);

        _validatePanel = BuildValidatePanel();
        _customXsltPanel = BuildCustomXsltPanel();
        _customXsltPanel.Visible = false;

        _mainHost.Controls.Add(_validatePanel);
        _mainHost.Controls.Add(_customXsltPanel);
        _mainHost.Controls.Add(_pageHeader);

        Controls.Add(_mainHost);
        Controls.Add(_sidebarDivider);
        Controls.Add(_sidebar);
    }

    private Panel BuildSidebar()
    {
        var sidebar = new Panel { Dock = DockStyle.Left, Width = 248, Padding = new Padding(16, 18, 16, 16) };

        _brandIconBox = new Panel { Location = new Point(16, 18), Size = new Size(38, 38) };
        _brandIconBox.Paint += (_, e) =>
        {
            using var path = VectorIcons.RoundedRect(new Rectangle(0, 0, 37, 37), 8);
            using var brush = new SolidBrush(_palette.Primary);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            e.Graphics.FillPath(brush, path);
            VectorIcons.Draw(e.Graphics, VectorIconKind.ShieldCheck, new RectangleF(9, 9, 20, 20), _palette.OnPrimary, 2f);
        };

        _lblBrandName = new Label
        {
            Text = "BelgeDoğrula",
            Location = new Point(64, 17),
            AutoSize = true,
            Font = new Font("Segoe UI", 12f, FontStyle.Bold)
        };
        _lblBrandSub = new Label
        {
            Text = "GİB UBL-TR 1.2.1",
            Location = new Point(65, 40),
            AutoSize = true,
            Font = new Font("Segoe UI", 8f, FontStyle.Bold)
        };

        _btnNavValidate = new ModernButton
        {
            Text = "Belge Doğrula & Zarf",
            Variant = ButtonVariant.SidebarNav,
            Icon = VectorIconKind.ShieldCheck,
            IsActiveNav = true,
            Location = new Point(16, 82),
            Size = new Size(216, 42),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
        };
        _btnNavCustomXslt = new ModernButton
        {
            Text = "XML + XSLT Önizleme",
            Variant = ButtonVariant.SidebarNav,
            Icon = VectorIconKind.Code,
            IsActiveNav = false,
            Location = new Point(16, 130),
            Size = new Size(216, 42),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular)
        };

        _btnNavValidate.Click += (_, _) => SwitchMode(false);
        _btnNavCustomXslt.Click += (_, _) => SwitchMode(true);

        // Bottom status & theme section
        _pkgStatusCard = new RoundedCard
        {
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            Size = new Size(216, 66),
            Padding = new Padding(12, 10, 12, 10)
        };
        _lblPkgStatusTitle = new Label
        {
            Text = "GİB Paketi Yükleniyor...",
            Location = new Point(12, 10),
            Size = new Size(192, 20),
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            AutoEllipsis = true
        };
        _lblPkgStatusDetail = new Label
        {
            Text = "Şema ve şematron hazırlanıyor",
            Location = new Point(12, 34),
            Size = new Size(192, 20),
            Font = new Font("Segoe UI", 8f),
            AutoEllipsis = true
        };
        _pkgStatusCard.Controls.AddRange([_lblPkgStatusTitle, _lblPkgStatusDetail]);

        _privacyCard = new RoundedCard
        {
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            Size = new Size(216, 70),
            Padding = new Padding(12, 10, 12, 10)
        };
        _lblPrivacyTitle = new Label
        {
            Text = "Sıfır Veri Saklama",
            Location = new Point(12, 10),
            AutoSize = true,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
        };
        _lblPrivacyDesc = new Label
        {
            Text = "Dosyalar işlem sonrası silinir, kayıt tutulmaz.",
            Location = new Point(12, 30),
            Size = new Size(192, 32),
            Font = new Font("Segoe UI", 7.8f)
        };
        _privacyCard.Controls.AddRange([_lblPrivacyTitle, _lblPrivacyDesc]);

        _btnThemeToggle = new ModernButton
        {
            Text = _isDark ? "Açık Tema" : "Koyu Tema",
            Variant = ButtonVariant.Secondary,
            Icon = _isDark ? VectorIconKind.Sun : VectorIconKind.Moon,
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            Size = new Size(216, 40),
            Font = new Font("Segoe UI", 9f, FontStyle.Bold)
        };
        _btnThemeToggle.Click += (_, _) => ToggleTheme();

        sidebar.Resize += (_, _) =>
        {
            int h = sidebar.ClientSize.Height;
            _btnThemeToggle.Location = new Point(16, h - 56);
            _privacyCard.Location = new Point(16, _btnThemeToggle.Top - 80);
            _pkgStatusCard.Location = new Point(16, _privacyCard.Top - 76);
        };

        sidebar.Controls.AddRange([
            _brandIconBox, _lblBrandName, _lblBrandSub,
            _btnNavValidate, _btnNavCustomXslt,
            _pkgStatusCard, _privacyCard, _btnThemeToggle
        ]);
        return sidebar;
    }

    private Panel BuildValidatePanel()
    {
        var panel = new Panel { Dock = DockStyle.Fill };

        _uploadCard = new RoundedCard { Dock = DockStyle.Top, Height = 192, Padding = new Padding(16) };

        _dropZone = new DropZoneCard
        {
            Dock = DockStyle.Top,
            Height = 122,
            TitleText = "XML veya ZIP dosyanızı buraya sürükleyin veya seçmek için tıklayın",
            SubtitleText = "Desteklenen formatlar: .xml, .zip · Maksimum 50 MB"
        };
        _dropZone.Click += (_, _) => BrowseValidateFile();
        _dropZone.DragEnter += (_, e) =>
        {
            if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
            {
                e.Effect = DragDropEffects.Copy;
                _dropZone.IsDragOver = true;
                _dropZone.ApplyPalette(_palette);
            }
        };
        _dropZone.DragLeave += (_, _) =>
        {
            _dropZone.IsDragOver = false;
            _dropZone.ApplyPalette(_palette);
        };
        _dropZone.DragDrop += (_, e) =>
        {
            _dropZone.IsDragOver = false;
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
            {
                SelectValidateFile(files[0]);
            }
            else
            {
                _dropZone.ApplyPalette(_palette);
            }
        };

        var controlsRow = new Panel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(0, 8, 0, 0) };
        _chkSchema = new OptionChip { Text = "Şema (XSD)", Checked = true, Location = new Point(0, 8), Width = 124 };
        _chkSchematron = new OptionChip { Text = "Şematron", Checked = true, Location = new Point(132, 8), Width = 114 };
        _chkSignature = new OptionChip { Text = "e-İmza / Mühür", Checked = true, Location = new Point(254, 8), Width = 148 };
        _chkPreview = new OptionChip { Text = "HTML Önizleme", Checked = true, Location = new Point(410, 8), Width = 146 };

        _btnClearFile = new ModernButton
        {
            Text = "Temizle",
            Icon = VectorIconKind.Trash,
            Size = new Size(100, 36),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Visible = false
        };
        _btnValidate = new ModernButton
        {
            Text = "Doğrulamayı Başlat",
            Variant = ButtonVariant.Primary,
            Icon = VectorIconKind.Play,
            Size = new Size(176, 36),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Enabled = false,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
        };

        controlsRow.Resize += (_, _) =>
        {
            _btnValidate.Location = new Point(controlsRow.ClientSize.Width - _btnValidate.Width, 8);
            _btnClearFile.Location = new Point(_btnValidate.Left - 8 - _btnClearFile.Width, 8);
        };
        _btnClearFile.Click += (_, _) => ClearValidateFile();
        _btnValidate.Click += async (_, _) => await RunValidationAsync();

        controlsRow.Controls.AddRange([_chkSchema, _chkSchematron, _chkSignature, _chkPreview, _btnClearFile, _btnValidate]);

        _progressValidate = new ProgressBar { Dock = DockStyle.Bottom, Height = 3, Style = ProgressBarStyle.Marquee, Visible = false };

        _uploadCard.Controls.Add(controlsRow);
        _uploadCard.Controls.Add(_dropZone);
        _uploadCard.Controls.Add(_progressValidate);

        // Envelope bar
        _envelopeCard = new RoundedCard { Dock = DockStyle.Top, Height = 74, Padding = new Padding(14, 10, 14, 10), Visible = false };
        _lblEnvelopeTitle = new Label { Location = new Point(14, 8), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
        _lblEnvelopeMeta = new Label { Location = new Point(140, 8), AutoSize = true, Font = new Font("Segoe UI", 8.5f) };
        _cmbEnvelopeDocs = new ComboBox { Location = new Point(14, 34), Width = 440, DropDownStyle = ComboBoxStyle.DropDownList };
        _btnSaveSelectedXml = new ModernButton { Text = "Seçili XML'i Kaydet", Icon = VectorIconKind.Download, Size = new Size(165, 32), Anchor = AnchorStyles.Top | AnchorStyles.Right };
        _btnExtractAllXml = new ModernButton { Text = "Tümünü Klasöre Çıkar", Icon = VectorIconKind.Folder, Size = new Size(185, 32), Anchor = AnchorStyles.Top | AnchorStyles.Right };

        _envelopeCard.Resize += (_, _) =>
        {
            _btnExtractAllXml.Location = new Point(_envelopeCard.ClientSize.Width - _btnExtractAllXml.Width - 14, 31);
            _btnSaveSelectedXml.Location = new Point(_btnExtractAllXml.Left - 8 - _btnSaveSelectedXml.Width, 31);
            _cmbEnvelopeDocs.Width = Math.Max(220, _btnSaveSelectedXml.Left - 26);
        };
        _cmbEnvelopeDocs.SelectedIndexChanged += (_, _) =>
        {
            if (_currentResponse is not null && _cmbEnvelopeDocs.SelectedIndex >= 0 && _cmbEnvelopeDocs.SelectedIndex < _currentResponse.Documents.Count)
            {
                DisplayDocument(_currentResponse.Documents[_cmbEnvelopeDocs.SelectedIndex]);
            }
        };
        _btnSaveSelectedXml.Click += (_, _) => SaveCurrentDocumentXml();
        _btnExtractAllXml.Click += (_, _) => ExtractAllEnvelopeXmls();

        _envelopeCard.Controls.AddRange([_lblEnvelopeTitle, _lblEnvelopeMeta, _cmbEnvelopeDocs, _btnSaveSelectedXml, _btnExtractAllXml]);

        // Results Card with ModernTabBar
        _resultsCard = new RoundedCard { Dock = DockStyle.Fill, Padding = new Padding(1), Visible = false };

        _docHeaderBar = new Panel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(16, 10, 16, 6) };
        _lblDocTypeBadge = new Label
        {
            Location = new Point(16, 11),
            AutoSize = true,
            Padding = new Padding(8, 3, 8, 3),
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
        };
        _lblDocFileName = new Label
        {
            Location = new Point(120, 13),
            AutoSize = true,
            Font = new Font("Consolas", 10f, FontStyle.Bold)
        };
        _lblProcessingTime = new Label
        {
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            AutoSize = true,
            Font = new Font("Consolas", 8.5f)
        };
        _docHeaderBar.Resize += (_, _) =>
        {
            _lblProcessingTime.Location = new Point(_docHeaderBar.ClientSize.Width - _lblProcessingTime.Width - 16, 14);
        };
        _docHeaderBar.Controls.AddRange([_lblDocTypeBadge, _lblDocFileName, _lblProcessingTime]);

        _tabBar = new ModernTabBar { Dock = DockStyle.Top };
        _tabBar.SetTabs("Özet", "Şema (XSD)", "Şematron", "e-İmza", "XML & Hata Satırları", "HTML Önizleme");
        _tabBar.SelectedIndexChanged += (_, _) => SwitchResultTab(_tabBar.SelectedIndex);

        _tabContentHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16) };
        _tabPages =
        [
            BuildSummaryTabPage(),
            BuildIssuesTabPage(out _schemaPassBanner, out _lblSchemaPass, out _gridSchemaIssues),
            BuildIssuesTabPage(out _schematronPassBanner, out _lblSchematronPass, out _gridSchematronIssues),
            BuildSignatureTabPage(),
            BuildXmlTabPage(),
            BuildPreviewTabPage()
        ];
        foreach (var page in _tabPages)
        {
            page.Dock = DockStyle.Fill;
            page.Visible = false;
            _tabContentHost.Controls.Add(page);
        }
        _tabPages[0].Visible = true;

        _resultsCard.Controls.Add(_tabContentHost);
        _resultsCard.Controls.Add(_tabBar);
        _resultsCard.Controls.Add(_docHeaderBar);

        var sp1 = new Panel { Dock = DockStyle.Top, Height = 12 };
        var sp2 = new Panel { Dock = DockStyle.Top, Height = 12 };

        panel.Controls.Add(_resultsCard);
        panel.Controls.Add(sp2);
        panel.Controls.Add(_envelopeCard);
        panel.Controls.Add(sp1);
        panel.Controls.Add(_uploadCard);

        return panel;
    }

    private void SwitchResultTab(int index)
    {
        for (int i = 0; i < _tabPages.Length; i++)
        {
            _tabPages[i].Visible = i == index;
        }
    }

    private Panel BuildSummaryTabPage()
    {
        var page = new Panel();

        _summaryCardsPanel = new Panel { Dock = DockStyle.Top, Height = 94 };
        _cardSchema = CreateMetricCard(0, out _lblCardSchemaTitle, out _lblCardSchemaVal, out _lblCardSchemaSub);
        _cardSchematron = CreateMetricCard(1, out _lblCardSchematronTitle, out _lblCardSchematronVal, out _lblCardSchematronSub);
        _cardSignature = CreateMetricCard(2, out _lblCardSigTitle, out _lblCardSigVal, out _lblCardSigSub);
        _summaryCardsPanel.Controls.AddRange([_cardSchema, _cardSchematron, _cardSignature]);
        _summaryCardsPanel.Resize += (_, _) => LayoutSummaryCards();

        var actionsBar = new Panel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(0, 10, 0, 0) };
        _btnCopyUuid = new ModernButton { Text = "ETTN (UUID) Kopyala", Icon = VectorIconKind.Copy, Location = new Point(0, 10), Size = new Size(176, 36) };
        _btnSaveDocXml = new ModernButton { Text = "Belge XML'ini Kaydet", Icon = VectorIconKind.Download, Location = new Point(186, 10), Size = new Size(176, 36) };
        _btnCopyUuid.Click += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(_currentDoc?.Uuid)) Clipboard.SetText(_currentDoc.Uuid);
        };
        _btnSaveDocXml.Click += (_, _) => SaveCurrentDocumentXml();
        actionsBar.Controls.AddRange([_btnCopyUuid, _btnSaveDocXml]);

        _gridSummaryMeta = CreateReadOnlyGrid();
        _gridSummaryMeta.Columns.Add("Alan", "Belge Alanı");
        _gridSummaryMeta.Columns.Add("Deger", "Değer");
        _gridSummaryMeta.Columns[0].Width = 220;
        _gridSummaryMeta.Columns[1].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;

        page.Controls.Add(_gridSummaryMeta);
        page.Controls.Add(actionsBar);
        page.Controls.Add(_summaryCardsPanel);
        return page;
    }

    private RoundedCard CreateMetricCard(int index, out Label title, out Label val, out Label sub)
    {
        var card = new RoundedCard { Tag = index, CornerRadius = 8 };
        title = new Label { Location = new Point(16, 10), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
        val = new Label { Location = new Point(16, 30), AutoSize = true, Font = new Font("Segoe UI", 12.5f, FontStyle.Bold) };
        sub = new Label { Location = new Point(16, 58), AutoSize = true, Font = new Font("Segoe UI", 8.5f) };
        card.Controls.AddRange([title, val, sub]);
        return card;
    }

    private void LayoutSummaryCards()
    {
        int gap = 12;
        int w = Math.Max(180, (_summaryCardsPanel.ClientSize.Width - gap * 2) / 3);
        foreach (var card in new[] { _cardSchema, _cardSchematron, _cardSignature })
        {
            int idx = (int)card.Tag!;
            card.SetBounds(idx * (w + gap), 0, w, 84);
        }
    }

    private Panel BuildIssuesTabPage(out RoundedCard passBanner, out Label passLabel, out DataGridView grid)
    {
        var page = new Panel();

        passBanner = new RoundedCard { Dock = DockStyle.Top, Height = 48, Visible = false };
        passLabel = new Label { Dock = DockStyle.Fill, Padding = new Padding(16, 0, 12, 0), TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
        passBanner.Controls.Add(passLabel);

        grid = CreateReadOnlyGrid();
        grid.Columns.Add("Seviye", "Seviye");
        grid.Columns.Add("Satir", "Satır");
        grid.Columns.Add("Kural", "Kural");
        grid.Columns.Add("Aciklama", "Açıklama (Satıra gitmek için çift tıklayın)");
        grid.Columns[0].Width = 85;
        grid.Columns[1].Width = 75;
        grid.Columns[2].Width = 140;
        grid.Columns[3].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;

        var localGrid = grid;
        localGrid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex < 0) return;
            var lineText = localGrid.Rows[e.RowIndex].Cells[1].Value?.ToString();
            if (int.TryParse(lineText, out int lineNo) && lineNo > 0)
            {
                JumpToXmlLine(lineNo);
            }
        };

        page.Controls.Add(grid);
        page.Controls.Add(passBanner);
        return page;
    }

    private Panel BuildSignatureTabPage()
    {
        var page = new Panel();

        _lstSigChecks = new ListBox
        {
            Dock = DockStyle.Top,
            Height = 138,
            BorderStyle = BorderStyle.FixedSingle,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 26,
            Font = new Font("Segoe UI", 9f)
        };
        _lstSigChecks.DrawItem += OnDrawSignatureCheckItem;

        var bottomBar = new Panel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(0, 10, 0, 0) };
        _btnCopyThumbprint = new ModernButton { Text = "Sertifika Thumbprint Kopyala", Icon = VectorIconKind.Copy, Location = new Point(0, 10), Size = new Size(220, 36) };
        _btnCopyThumbprint.Click += (_, _) =>
        {
            var tp = _currentDoc?.SignatureResult?.Certificate?.Thumbprint;
            if (!string.IsNullOrWhiteSpace(tp)) Clipboard.SetText(tp);
        };
        bottomBar.Controls.Add(_btnCopyThumbprint);

        _gridCertDetails = CreateReadOnlyGrid();
        _gridCertDetails.Columns.Add("Ozellik", "Sertifika Özelliği");
        _gridCertDetails.Columns.Add("Deger", "Değer");
        _gridCertDetails.Columns[0].Width = 220;
        _gridCertDetails.Columns[1].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;

        var spacer = new Panel { Dock = DockStyle.Top, Height = 10 };
        page.Controls.Add(_gridCertDetails);
        page.Controls.Add(bottomBar);
        page.Controls.Add(spacer);
        page.Controls.Add(_lstSigChecks);
        return page;
    }

    private void OnDrawSignatureCheckItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _lstSigChecks.Items.Count) return;
        var itemText = _lstSigChecks.Items[e.Index]?.ToString() ?? "";

        VectorIconKind icon = VectorIconKind.CheckCircle;
        Color iconColor = _palette.Success;
        string cleanText = itemText;

        if (itemText.StartsWith("OK|", StringComparison.Ordinal))
        {
            cleanText = itemText[3..];
        }
        else if (itemText.StartsWith("ERR|", StringComparison.Ordinal))
        {
            icon = VectorIconKind.XCircle;
            iconColor = _palette.Error;
            cleanText = itemText[4..];
        }
        else if (itemText.StartsWith("WARN|", StringComparison.Ordinal))
        {
            icon = VectorIconKind.AlertTriangle;
            iconColor = _palette.Warning;
            cleanText = itemText[5..];
        }

        using var bgBrush = new SolidBrush(_palette.Card);
        e.Graphics.FillRectangle(bgBrush, e.Bounds);

        VectorIcons.Draw(e.Graphics, icon, new RectangleF(e.Bounds.X + 8, e.Bounds.Y + 5, 16, 16), iconColor);
        var textRect = new Rectangle(e.Bounds.X + 30, e.Bounds.Y, e.Bounds.Width - 36, e.Bounds.Height);
        TextRenderer.DrawText(e.Graphics, cleanText, _lstSigChecks.Font, textRect, _palette.Foreground,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
    }

    private Panel BuildXmlTabPage()
    {
        var page = new Panel();
        _rtbXml = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            WordWrap = false,
            Font = new Font("Consolas", 9.5f),
            BorderStyle = BorderStyle.None
        };
        page.Controls.Add(_rtbXml);
        return page;
    }

    private Panel BuildPreviewTabPage()
    {
        var page = new Panel();
        var topBar = new Panel { Dock = DockStyle.Top, Height = 44 };

        _lblPreviewSource = new Label { Location = new Point(0, 11), AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
        _btnSavePreviewHtml = new ModernButton { Text = "HTML Kaydet", Icon = VectorIconKind.Download, Size = new Size(134, 34), Anchor = AnchorStyles.Top | AnchorStyles.Right };
        _btnOpenPreviewBrowser = new ModernButton { Text = "Tarayıcıda Aç / Yazdır", Icon = VectorIconKind.ExternalLink, Size = new Size(184, 34), Anchor = AnchorStyles.Top | AnchorStyles.Right };

        topBar.Resize += (_, _) =>
        {
            _btnOpenPreviewBrowser.Location = new Point(topBar.ClientSize.Width - _btnOpenPreviewBrowser.Width, 4);
            _btnSavePreviewHtml.Location = new Point(_btnOpenPreviewBrowser.Left - 8 - _btnSavePreviewHtml.Width, 4);
        };

        _btnSavePreviewHtml.Click += (_, _) => SaveHtmlToFile(_currentDoc?.PreviewHtml, _currentDoc?.FileName);
        _btnOpenPreviewBrowser.Click += (_, _) => OpenHtmlInBrowser(_currentDoc?.PreviewHtml);

        topBar.Controls.AddRange([_lblPreviewSource, _btnSavePreviewHtml, _btnOpenPreviewBrowser]);

        _webPreview = new WebView2 { Dock = DockStyle.Fill };
        page.Controls.Add(_webPreview);
        page.Controls.Add(topBar);
        return page;
    }

    private Panel BuildCustomXsltPanel()
    {
        var panel = new Panel { Dock = DockStyle.Fill };

        _customTopCard = new RoundedCard { Dock = DockStyle.Top, Height = 186, Padding = new Padding(16) };

        var gridDrop = new TableLayoutPanel { Dock = DockStyle.Top, Height = 114, ColumnCount = 2, RowCount = 1 };
        gridDrop.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        gridDrop.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        _customXmlDrop = new DropZoneCard
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 8, 0),
            ZoneIcon = VectorIconKind.FileXml,
            TitleText = "1. XML Belgesi Seçin",
            SubtitleText = ".xml dosyası · Sürükleyin veya tıklayın"
        };
        _customXsltDrop = new DropZoneCard
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(8, 0, 0, 0),
            ZoneIcon = VectorIconKind.Code,
            TitleText = "2. XSLT Şablonu Seçin",
            SubtitleText = ".xslt veya .xsl dosyası · Sürükleyin veya tıklayın"
        };

        BindDropCard(_customXmlDrop, ".xml", "XML Dosyaları (*.xml)|*.xml", SelectCustomXml);
        BindDropCard(_customXsltDrop, ".xslt,.xsl", "XSLT Şablonları (*.xslt;*.xsl)|*.xslt;*.xsl", SelectCustomXslt);

        gridDrop.Controls.Add(_customXmlDrop, 0, 0);
        gridDrop.Controls.Add(_customXsltDrop, 1, 0);

        var actionRow = new Panel { Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(0, 8, 0, 0) };
        _btnClearCustom = new ModernButton { Text = "Temizle", Icon = VectorIconKind.Trash, Size = new Size(102, 36), Anchor = AnchorStyles.Top | AnchorStyles.Right, Enabled = false };
        _btnRenderCustom = new ModernButton
        {
            Text = "HTML Olarak Render Et",
            Variant = ButtonVariant.Primary,
            Icon = VectorIconKind.Play,
            Size = new Size(192, 36),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Enabled = false,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
        };

        actionRow.Resize += (_, _) =>
        {
            _btnRenderCustom.Location = new Point(actionRow.ClientSize.Width - _btnRenderCustom.Width, 8);
            _btnClearCustom.Location = new Point(_btnRenderCustom.Left - 8 - _btnClearCustom.Width, 8);
        };
        _btnClearCustom.Click += (_, _) => ClearCustomXslt();
        _btnRenderCustom.Click += async (_, _) => await RunCustomXsltRenderAsync();
        actionRow.Controls.AddRange([_btnClearCustom, _btnRenderCustom]);

        _customTopCard.Controls.Add(actionRow);
        _customTopCard.Controls.Add(gridDrop);

        _customResultCard = new RoundedCard { Dock = DockStyle.Fill, Padding = new Padding(16) };
        var resultBar = new Panel { Dock = DockStyle.Top, Height = 44 };
        _lblCustomResultInfo = new Label { Location = new Point(0, 12), AutoSize = true, Text = "HTML çıktısı burada görüntülenecek." };
        _btnSaveCustomHtml = new ModernButton { Text = "HTML Kaydet", Icon = VectorIconKind.Download, Size = new Size(134, 34), Enabled = false, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        _btnOpenCustomBrowser = new ModernButton { Text = "Tarayıcıda Aç / Yazdır", Icon = VectorIconKind.ExternalLink, Size = new Size(184, 34), Enabled = false, Anchor = AnchorStyles.Top | AnchorStyles.Right };

        resultBar.Resize += (_, _) =>
        {
            _btnOpenCustomBrowser.Location = new Point(resultBar.ClientSize.Width - _btnOpenCustomBrowser.Width, 4);
            _btnSaveCustomHtml.Location = new Point(_btnOpenCustomBrowser.Left - 8 - _btnSaveCustomHtml.Width, 4);
        };
        _btnSaveCustomHtml.Click += (_, _) => SaveHtmlToFile(_lastCustomHtml, Path.GetFileName(_customXmlPath));
        _btnOpenCustomBrowser.Click += (_, _) => OpenHtmlInBrowser(_lastCustomHtml);
        resultBar.Controls.AddRange([_lblCustomResultInfo, _btnSaveCustomHtml, _btnOpenCustomBrowser]);

        _webCustomPreview = new WebView2 { Dock = DockStyle.Fill };
        _customResultCard.Controls.Add(_webCustomPreview);
        _customResultCard.Controls.Add(resultBar);

        var spacer = new Panel { Dock = DockStyle.Top, Height = 12 };
        panel.Controls.Add(_customResultCard);
        panel.Controls.Add(spacer);
        panel.Controls.Add(_customTopCard);
        return panel;
    }

    private void BindDropCard(DropZoneCard card, string allowedExts, string dialogFilter, Action<string> onSelect)
    {
        var exts = allowedExts.Split(',');
        card.Click += (_, _) =>
        {
            using var dlg = new OpenFileDialog { Filter = dialogFilter };
            if (dlg.ShowDialog(this) == DialogResult.OK) onSelect(dlg.FileName);
        };
        card.DragEnter += (_, e) =>
        {
            if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
            {
                e.Effect = DragDropEffects.Copy;
                card.IsDragOver = true;
                card.ApplyPalette(_palette);
            }
        };
        card.DragLeave += (_, _) =>
        {
            card.IsDragOver = false;
            card.ApplyPalette(_palette);
        };
        card.DragDrop += (_, e) =>
        {
            card.IsDragOver = false;
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
            {
                var f = files[0];
                if (exts.Any(ext => f.EndsWith(ext, StringComparison.OrdinalIgnoreCase)))
                {
                    onSelect(f);
                    return;
                }
            }
            card.ApplyPalette(_palette);
        };
    }

    private static DataGridView CreateReadOnlyGrid() => new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        RowHeadersVisible = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells,
        DefaultCellStyle = { WrapMode = DataGridViewTriState.True }
    };

    private async Task InitializeAsync()
    {
        await Task.Run(() => _ = _packageManager.GetPackageInfo());
        var info = _packageManager.GetPackageInfo();
        if (info.IsLoaded)
        {
            _lblPkgStatusTitle.Text = $"GİB Paketi Hazır · {info.SchemaCount} Şema";
            _lblPkgStatusTitle.ForeColor = _palette.Success;
            _lblPkgStatusDetail.Text = info.SchematronLastModifiedUtc.HasValue
                ? $"Şematron: {info.SchematronLastModifiedUtc.Value.ToLocalTime():dd.MM.yyyy}"
                : "Şematron kuralları yüklü";
        }
        else
        {
            _lblPkgStatusTitle.Text = "GİB Paketi Yüklenemedi";
            _lblPkgStatusTitle.ForeColor = _palette.Error;
            _lblPkgStatusDetail.Text = info.LoadError ?? "Paket bulunamadı";
        }

        await EnsureWebViewAsync(_webPreview, ready => _webPreviewReady = ready);
        await EnsureWebViewAsync(_webCustomPreview, ready => _webCustomPreviewReady = ready);
    }

    private static async Task EnsureWebViewAsync(WebView2 webView, Action<bool> setReady)
    {
        try
        {
            await webView.EnsureCoreWebView2Async();
            setReady(true);
        }
        catch
        {
            setReady(false);
        }
    }

    private void SwitchMode(bool customXslt)
    {
        _validatePanel.Visible = !customXslt;
        _customXsltPanel.Visible = customXslt;

        _btnNavValidate.IsActiveNav = !customXslt;
        _btnNavValidate.Font = new Font("Segoe UI", 9.5f, !customXslt ? FontStyle.Bold : FontStyle.Regular);
        _btnNavCustomXslt.IsActiveNav = customXslt;
        _btnNavCustomXslt.Font = new Font("Segoe UI", 9.5f, customXslt ? FontStyle.Bold : FontStyle.Regular);

        _lblPageTitle.Text = customXslt
            ? "XML + XSLT HTML Önizleme"
            : "GİB e-Belge Doğrulama ve Zarf Ayrıştırma";
        _lblPageSubtitle.Text = customXslt
            ? "Herhangi bir UBL XML belgesini kendi XSLT (.xslt / .xsl) şablonunuzla güvenli şekilde HTML'e dönüştürün."
            : "UBL-TR XML belgelerinizi veya zarf (.zip / SBDH .xml) dosyalarınızı yükleyerek XSD, Şematron ve e-İmza kontrollerini yapın.";

        _btnNavValidate.Invalidate();
        _btnNavCustomXslt.Invalidate();
    }

    private void ToggleTheme()
    {
        _isDark = !_isDark;
        _palette = ThemeManager.GetPalette(_isDark);
        _btnThemeToggle.Text = _isDark ? "Açık Tema" : "Koyu Tema";
        _btnThemeToggle.Icon = _isDark ? VectorIconKind.Sun : VectorIconKind.Moon;
        ApplyTheme();
    }

    private void ApplyTheme()
    {
        var p = _palette;
        ThemeManager.ApplyWindowTitleBarTheme(this, _isDark);

        BackColor = p.Background;
        ForeColor = p.Foreground;
        _mainHost.BackColor = p.Background;
        _pageHeader.BackColor = p.Background;
        _lblPageTitle.ForeColor = p.Foreground;
        _lblPageSubtitle.ForeColor = p.MutedForeground;

        _sidebar.BackColor = p.SidebarBg;
        _sidebarDivider.BackColor = p.BorderSubtle;
        _lblBrandName.ForeColor = p.PrimaryText;
        _lblBrandSub.ForeColor = p.MutedForeground;
        _brandIconBox.Invalidate();

        StyleCard(_pkgStatusCard, p, p.SurfaceSubtle);
        var info = _packageManager.GetPackageInfo();
        _lblPkgStatusTitle.ForeColor = info.IsLoaded ? p.Success : p.Error;
        _lblPkgStatusDetail.ForeColor = p.MutedForeground;

        StyleCard(_privacyCard, p, p.SurfaceSubtle);
        _lblPrivacyTitle.ForeColor = p.PrimaryText;
        _lblPrivacyDesc.ForeColor = p.MutedForeground;

        _btnNavValidate.ApplyPalette(p);
        _btnNavCustomXslt.ApplyPalette(p);
        _btnThemeToggle.ApplyPalette(p);

        StyleCard(_uploadCard, p, p.Card);
        _dropZone.ApplyPalette(p);
        _chkSchema.ApplyPalette(p);
        _chkSchematron.ApplyPalette(p);
        _chkSignature.ApplyPalette(p);
        _chkPreview.ApplyPalette(p);
        _btnClearFile.ApplyPalette(p);
        _btnValidate.ApplyPalette(p);

        StyleCard(_envelopeCard, p, p.Card);
        _lblEnvelopeTitle.ForeColor = p.PrimaryText;
        _lblEnvelopeMeta.ForeColor = p.MutedForeground;
        _cmbEnvelopeDocs.BackColor = p.Card;
        _cmbEnvelopeDocs.ForeColor = p.Foreground;
        _btnSaveSelectedXml.ApplyPalette(p);
        _btnExtractAllXml.ApplyPalette(p);

        StyleCard(_resultsCard, p, p.Card);
        _docHeaderBar.BackColor = p.Card;
        _lblDocTypeBadge.BackColor = p.InfoBg;
        _lblDocTypeBadge.ForeColor = p.InfoFg;
        _lblDocFileName.ForeColor = p.Foreground;
        _lblProcessingTime.ForeColor = p.MutedForeground;
        _tabBar.ApplyPalette(p);
        _tabContentHost.BackColor = p.Card;

        _btnCopyUuid.ApplyPalette(p);
        _btnSaveDocXml.ApplyPalette(p);
        _btnCopyThumbprint.ApplyPalette(p);
        _btnSavePreviewHtml.ApplyPalette(p);
        _btnOpenPreviewBrowser.ApplyPalette(p);

        StyleCard(_schemaPassBanner, p, p.SuccessBg, p.Success);
        _lblSchemaPass.ForeColor = p.Success;
        StyleCard(_schematronPassBanner, p, p.SuccessBg, p.Success);
        _lblSchematronPass.ForeColor = p.Success;

        ThemeManager.StyleDataGrid(_gridSummaryMeta, p);
        ThemeManager.StyleDataGrid(_gridSchemaIssues, p);
        ThemeManager.StyleDataGrid(_gridSchematronIssues, p);
        ThemeManager.StyleDataGrid(_gridCertDetails, p);

        _lstSigChecks.BackColor = p.Card;
        _lstSigChecks.ForeColor = p.Foreground;
        _rtbXml.BackColor = p.CodeBg;
        _rtbXml.ForeColor = p.CodeFg;
        _lblPreviewSource.ForeColor = p.PrimaryText;

        StyleCard(_customTopCard, p, p.Card);
        _customXmlDrop.ApplyPalette(p);
        _customXsltDrop.ApplyPalette(p);
        _btnClearCustom.ApplyPalette(p);
        _btnRenderCustom.ApplyPalette(p);

        StyleCard(_customResultCard, p, p.Card);
        _lblCustomResultInfo.ForeColor = p.MutedForeground;
        _btnSaveCustomHtml.ApplyPalette(p);
        _btnOpenCustomBrowser.ApplyPalette(p);

        if (_currentDoc is not null)
        {
            DisplayDocument(_currentDoc);
        }
    }

    private static void StyleCard(RoundedCard card, ThemePalette p, Color bg, Color? leftAccent = null)
    {
        card.CardBackColor = bg;
        card.BorderColor = p.BorderSubtle;
        card.LeftAccentColor = leftAccent;
        card.Invalidate();
    }

    private void BrowseValidateFile()
    {
        using var dlg = new OpenFileDialog { Filter = "e-Belge & Zarf Dosyaları (*.xml;*.zip)|*.xml;*.zip" };
        if (dlg.ShowDialog(this) == DialogResult.OK) SelectValidateFile(dlg.FileName);
    }

    private void SelectValidateFile(string path)
    {
        var ext = Path.GetExtension(path);
        if (!string.Equals(ext, ".xml", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(ext, ".zip", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show(this, "Yalnızca .xml veya .zip uzantılı dosyalar desteklenmektedir.", "Geçersiz Dosya", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _selectedFilePath = path;
        var len = new FileInfo(path).Length;
        _dropZone.HasFile = true;
        _dropZone.TitleText = Path.GetFileName(path);
        _dropZone.SubtitleText = $"Seçilen dosya: {len / 1024.0:F1} KB";
        _dropZone.ApplyPalette(_palette);
        _btnClearFile.Visible = true;
        _btnValidate.Enabled = true;
    }

    private void ClearValidateFile()
    {
        _selectedFilePath = null;
        _currentResponse = null;
        _currentDoc = null;
        _dropZone.HasFile = false;
        _dropZone.TitleText = "XML veya ZIP dosyanızı buraya sürükleyin veya seçmek için tıklayın";
        _dropZone.SubtitleText = "Desteklenen formatlar: .xml, .zip · Maksimum 50 MB";
        _dropZone.ApplyPalette(_palette);
        _btnClearFile.Visible = false;
        _btnValidate.Enabled = false;
        _envelopeCard.Visible = false;
        _resultsCard.Visible = false;
    }

    private async Task RunValidationAsync()
    {
        if (string.IsNullOrWhiteSpace(_selectedFilePath) || !File.Exists(_selectedFilePath)) return;

        _btnValidate.Enabled = false;
        _progressValidate.Visible = true;

        try
        {
            var flags = new ValidationFlags
            {
                RunSchema = _chkSchema.Checked,
                RunSchematron = _chkSchematron.Checked,
                RunSignature = _chkSignature.Checked,
                GeneratePreview = _chkPreview.Checked
            };

            var filePath = _selectedFilePath;
            var response = await Task.Run(async () =>
            {
                await using var fs = File.OpenRead(filePath);
                return await _orchestrator.ValidateAsync(fs, Path.GetFileName(filePath), flags);
            });

            _currentResponse = response;
            RenderValidationResponse(response);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Doğrulama Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _progressValidate.Visible = false;
            _btnValidate.Enabled = _selectedFilePath is not null;
        }
    }

    private void RenderValidationResponse(ValidationResponse response)
    {
        _resultsCard.Visible = true;
        _lblProcessingTime.Text = $"{response.ProcessingTimeMs} ms";
        _lblProcessingTime.Location = new Point(_docHeaderBar.ClientSize.Width - _lblProcessingTime.Width - 16, 14);

        if (response.IsEnvelope)
        {
            _envelopeCard.Visible = true;
            var meta = response.EnvelopeMetadata;
            _lblEnvelopeTitle.Text = response.EnvelopeType ?? "Zarf";
            _lblEnvelopeMeta.Text = meta is not null
                ? $"Gönderici VKN: {meta.SenderVkn ?? "-"} · Alıcı VKN: {meta.ReceiverVkn ?? "-"} · {response.Documents.Count} Belge"
                : $"{response.Documents.Count} XML Belgesi";

            _cmbEnvelopeDocs.Items.Clear();
            foreach (var doc in response.Documents)
            {
                var ok = (!doc.SchemaExecuted || doc.SchemaValid) && (!doc.SchematronExecuted || doc.SchematronValid);
                _cmbEnvelopeDocs.Items.Add($"{doc.FileName} — {doc.DocumentType} ({(ok ? "Geçti" : "Hatalı")})");
            }

            if (_cmbEnvelopeDocs.Items.Count > 0) _cmbEnvelopeDocs.SelectedIndex = 0;
        }
        else
        {
            _envelopeCard.Visible = false;
            if (response.Documents.Count > 0) DisplayDocument(response.Documents[0]);
        }
    }

    private void DisplayDocument(DocumentValidationResult doc)
    {
        _currentDoc = doc;
        _lblDocTypeBadge.Text = doc.DocumentType;
        _lblDocFileName.Text = doc.FileName;
        _lblDocFileName.Location = new Point(_lblDocTypeBadge.Right + 10, 13);

        // Update tab badges
        UpdateIssueTabBadge(1, doc.SchemaExecuted, doc.SchemaValid, doc.SchemaIssues.Count);
        UpdateIssueTabBadge(2, doc.SchematronExecuted, doc.SchematronValid, doc.SchematronIssues.Count);

        var sig = doc.SignatureResult;
        if (!doc.SignatureExecuted)
        {
            _tabBar.UpdateBadge(3, "Atlandı", _palette.Muted, _palette.MutedForeground);
        }
        else if (sig?.HasSignature != true)
        {
            _tabBar.UpdateBadge(3, "Yok", _palette.WarningBg, _palette.Warning);
        }
        else if (sig.IsCryptographicallyValid)
        {
            _tabBar.UpdateBadge(3, "Geçerli", _palette.SuccessBg, _palette.Success);
        }
        else
        {
            _tabBar.UpdateBadge(3, "Geçersiz", _palette.ErrorBg, _palette.Error);
        }

        // Summary KPI cards
        StyleMetricCard(_cardSchema, _lblCardSchemaTitle, _lblCardSchemaVal, _lblCardSchemaSub,
            "ŞEMA (XSD)", !doc.SchemaExecuted ? null : doc.SchemaValid,
            !doc.SchemaExecuted ? "Atlandı" : doc.SchemaValid ? "Geçti" : "Başarısız",
            $"{doc.SchemaIssues.Count} bulgu");

        StyleMetricCard(_cardSchematron, _lblCardSchematronTitle, _lblCardSchematronVal, _lblCardSchematronSub,
            "ŞEMATRON (GİB)", !doc.SchematronExecuted ? null : doc.SchematronValid,
            !doc.SchematronExecuted ? "Atlandı" : doc.SchematronValid ? "Geçti" : "Başarısız",
            $"{doc.SchematronIssues.Count} bulgu");

        bool? sigState = !doc.SignatureExecuted ? null : sig is { HasSignature: true, IsCryptographicallyValid: true };
        string sigText = !doc.SignatureExecuted ? "Atlandı" : sig?.HasSignature != true ? "İmza Yok" : sig.IsCryptographicallyValid ? "Geçti" : "Geçersiz";
        string sigSub = !doc.SignatureExecuted ? "Çalıştırılmadı" : sig?.HasSignature != true ? "Belgede XML imza yok" : sig.IsCryptographicallyValid ? "Kriptografik geçerli" : "İmza geçersiz";
        StyleMetricCard(_cardSignature, _lblCardSigTitle, _lblCardSigVal, _lblCardSigSub,
            "E-İMZA / MALİ MÜHÜR", sigState, sigText, sigSub);

        _gridSummaryMeta.Rows.Clear();
        _gridSummaryMeta.Rows.Add("Dosya Adı", doc.FileName);
        _gridSummaryMeta.Rows.Add("Belge Türü", doc.DocumentType);
        _gridSummaryMeta.Rows.Add("Belge No / ID", doc.DocumentId ?? "-");
        _gridSummaryMeta.Rows.Add("UUID (ETTN)", doc.Uuid ?? "-");
        _gridSummaryMeta.Rows.Add("Senaryo (ProfileID)", doc.ProfileId ?? "-");
        _gridSummaryMeta.Rows.Add("Düzenleme Tarihi", doc.IssueDate ?? "-");
        _gridSummaryMeta.Rows.Add("Gönderici", $"{doc.SenderName ?? "-"} ({doc.SenderVkn ?? "-"})");
        _gridSummaryMeta.Rows.Add("Alıcı", $"{doc.ReceiverName ?? "-"} ({doc.ReceiverVkn ?? "-"})");
        _gridSummaryMeta.Rows.Add("Ödenecek Tutar", $"{doc.PayableAmount ?? "-"} {doc.CurrencyCode ?? ""}".Trim());

        FillIssuesTab(_schemaPassBanner, _lblSchemaPass, _gridSchemaIssues, doc.SchemaExecuted, doc.SchemaIssues, "Şema (XSD) doğrulaması hatasız tamamlandı.");
        FillIssuesTab(_schematronPassBanner, _lblSchematronPass, _gridSchematronIssues, doc.SchematronExecuted, doc.SchematronIssues, "GİB Şematron doğrulaması hatasız tamamlandı.");

        _lstSigChecks.Items.Clear();
        _gridCertDetails.Rows.Clear();
        if (sig is not null)
        {
            foreach (var c in sig.Checks) _lstSigChecks.Items.Add("OK|" + c);
            foreach (var e in sig.Errors) _lstSigChecks.Items.Add("ERR|" + e);
            foreach (var w in sig.Warnings) _lstSigChecks.Items.Add("WARN|" + w);

            if (sig.Certificate is { } cert)
            {
                _gridCertDetails.Rows.Add("İmza Sahibi (CN)", cert.CommonName ?? "-");
                _gridCertDetails.Rows.Add("VKN / TCKN (Serial)", cert.SerialOrTaxId ?? "-");
                _gridCertDetails.Rows.Add("Kurum (O)", cert.Organization ?? "-");
                _gridCertDetails.Rows.Add("Yayıncı (Issuer)", cert.IssuerName ?? "-");
                _gridCertDetails.Rows.Add("Geçerlilik", $"{cert.NotBefore.ToLocalTime():dd.MM.yyyy} – {cert.NotAfter.ToLocalTime():dd.MM.yyyy}");
                _gridCertDetails.Rows.Add("XAdES İmza Zamanı", sig.SigningTime ?? "-");
                _gridCertDetails.Rows.Add("Thumbprint", cert.Thumbprint ?? "-");
            }
        }

        RenderXmlRichText(doc.RawXml, [.. doc.SchemaIssues, .. doc.SchematronIssues]);

        _lblPreviewSource.Text = string.IsNullOrWhiteSpace(doc.PreviewXsltSource)
            ? "HTML Önizleme üretilemedi veya seçilmedi."
            : $"XSLT Kaynağı: {doc.PreviewXsltSource}";
        _btnSavePreviewHtml.Enabled = !string.IsNullOrWhiteSpace(doc.PreviewHtml);
        _btnOpenPreviewBrowser.Enabled = !string.IsNullOrWhiteSpace(doc.PreviewHtml);

        if (_webPreviewReady)
        {
            _webPreview.NavigateToString(doc.PreviewHtml ?? "<p style='font-family:sans-serif;padding:24px;color:#475569;'>HTML önizleme yok.</p>");
        }
    }

    private void UpdateIssueTabBadge(int tabIndex, bool executed, bool valid, int count)
    {
        if (!executed) _tabBar.UpdateBadge(tabIndex, "-", _palette.Muted, _palette.MutedForeground);
        else if (valid) _tabBar.UpdateBadge(tabIndex, "0", _palette.SuccessBg, _palette.Success);
        else _tabBar.UpdateBadge(tabIndex, count.ToString(), _palette.ErrorBg, _palette.Error);
    }

    private void StyleMetricCard(RoundedCard card, Label lblTitle, Label lblVal, Label lblSub, string title, bool? ok, string valueText, string subText)
    {
        var p = _palette;
        card.CardBackColor = ok is true ? p.SuccessBg : ok is false ? p.ErrorBg : p.SurfaceSubtle;
        card.BorderColor = p.BorderSubtle;
        card.LeftAccentColor = ok is true ? p.Success : ok is false ? p.Error : p.MutedForeground;
        card.Invalidate();

        lblTitle.Text = title;
        lblTitle.ForeColor = p.MutedForeground;
        lblVal.Text = valueText;
        lblVal.ForeColor = ok is true ? p.Success : ok is false ? p.Error : p.Foreground;
        lblSub.Text = subText;
        lblSub.ForeColor = p.MutedForeground;
    }

    private static void FillIssuesTab(RoundedCard banner, Label bannerLabel, DataGridView grid, bool executed, List<ValidationIssue> issues, string okMessage)
    {
        grid.Rows.Clear();
        if (!executed)
        {
            banner.Visible = true;
            bannerLabel.Text = "Bu kontrol çalıştırılmadı.";
            grid.Visible = false;
            return;
        }

        if (issues.Count == 0)
        {
            banner.Visible = true;
            bannerLabel.Text = okMessage;
            grid.Visible = false;
            return;
        }

        banner.Visible = false;
        grid.Visible = true;
        foreach (var issue in issues)
        {
            grid.Rows.Add(
                issue.Severity == "Warning" ? "Uyarı" : "Hata",
                issue.LineNumber?.ToString() ?? "-",
                issue.RuleId ?? "-",
                issue.Message);
        }
    }

    private void RenderXmlRichText(string? rawXml, List<ValidationIssue> allIssues)
    {
        _rtbXml.Clear();
        _xmlLineRanges.Clear();
        if (string.IsNullOrEmpty(rawXml)) return;

        var issueMap = allIssues
            .Where(i => i.LineNumber.HasValue)
            .GroupBy(i => i.LineNumber!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        var lines = rawXml.Replace("\r\n", "\n").Split('\n');
        var sb = new StringBuilder(rawXml.Length + lines.Length * 16);
        var lineMeta = new List<(int Start, int Len, bool IsErr, bool IsWarn)>(lines.Length);

        for (int idx = 0; idx < lines.Length; idx++)
        {
            int ln = idx + 1;
            int start = sb.Length;
            var lineText = $"{ln,5} | {lines[idx]}";
            sb.Append(lineText).Append('\n');
            int len = lineText.Length;

            if (issueMap.TryGetValue(ln, out var lineIssues))
            {
                bool hasErr = lineIssues.Any(i => i.Severity != "Warning");
                lineMeta.Add((start, len, hasErr, !hasErr));
                foreach (var li in lineIssues)
                {
                    sb.Append($"      ↳ [{li.Source}] {li.Message}\n");
                }
            }
            else
            {
                lineMeta.Add((start, len, false, false));
            }

            _xmlLineRanges.Add((start, len));
        }

        _rtbXml.Text = sb.ToString();
        foreach (var (start, len, isErr, isWarn) in lineMeta)
        {
            if (!isErr && !isWarn) continue;
            _rtbXml.Select(start, len);
            _rtbXml.SelectionBackColor = isErr ? Color.FromArgb(127, 29, 29) : Color.FromArgb(120, 53, 15);
            _rtbXml.SelectionColor = Color.White;
        }
        _rtbXml.Select(0, 0);
    }

    private void JumpToXmlLine(int lineNumber)
    {
        if (lineNumber < 1 || lineNumber > _xmlLineRanges.Count) return;

        _tabBar.SelectedIndex = 4; // XML & Hata Satırları
        var (start, len) = _xmlLineRanges[lineNumber - 1];
        _rtbXml.Select(start, len);
        _rtbXml.ScrollToCaret();
        _rtbXml.Focus();
    }

    private void SaveCurrentDocumentXml()
    {
        if (_currentDoc?.RawXml is null) return;
        using var dlg = new SaveFileDialog { FileName = _currentDoc.FileName, Filter = "XML Dosyası (*.xml)|*.xml" };
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            File.WriteAllText(dlg.FileName, _currentDoc.RawXml, new UTF8Encoding(false));
        }
    }

    private void ExtractAllEnvelopeXmls()
    {
        if (_currentResponse is null || _currentResponse.Documents.Count == 0) return;
        using var dlg = new FolderBrowserDialog { Description = "Zarftan çıkarılan XML dosyalarının kaydedileceği klasörü seçin" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        foreach (var doc in _currentResponse.Documents)
        {
            if (string.IsNullOrEmpty(doc.RawXml)) continue;
            var outPath = Path.Combine(dlg.SelectedPath, Path.GetFileName(doc.FileName));
            File.WriteAllText(outPath, doc.RawXml, new UTF8Encoding(false));
        }

        MessageBox.Show(this, $"{_currentResponse.Documents.Count} XML dosyası kaydedildi.", "Tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void SelectCustomXml(string path)
    {
        _customXmlPath = path;
        _customXmlDrop.HasFile = true;
        _customXmlDrop.TitleText = Path.GetFileName(path);
        _customXmlDrop.SubtitleText = $"{new FileInfo(path).Length / 1024.0:F1} KB";
        _customXmlDrop.ApplyPalette(_palette);
        UpdateCustomButtons();
    }

    private void SelectCustomXslt(string path)
    {
        _customXsltPath = path;
        _customXsltDrop.HasFile = true;
        _customXsltDrop.TitleText = Path.GetFileName(path);
        _customXsltDrop.SubtitleText = $"{new FileInfo(path).Length / 1024.0:F1} KB";
        _customXsltDrop.ApplyPalette(_palette);
        UpdateCustomButtons();
    }

    private void ClearCustomXslt()
    {
        _customXmlPath = null;
        _customXsltPath = null;
        _lastCustomHtml = null;

        _customXmlDrop.HasFile = false;
        _customXmlDrop.TitleText = "1. XML Belgesi Seçin";
        _customXmlDrop.SubtitleText = ".xml dosyası · Sürükleyin veya tıklayın";
        _customXmlDrop.ApplyPalette(_palette);

        _customXsltDrop.HasFile = false;
        _customXsltDrop.TitleText = "2. XSLT Şablonu Seçin";
        _customXsltDrop.SubtitleText = ".xslt veya .xsl dosyası · Sürükleyin veya tıklayın";
        _customXsltDrop.ApplyPalette(_palette);

        _lblCustomResultInfo.Text = "HTML çıktısı burada görüntülenecek.";
        _btnSaveCustomHtml.Enabled = false;
        _btnOpenCustomBrowser.Enabled = false;
        UpdateCustomButtons();
        if (_webCustomPreviewReady) _webCustomPreview.NavigateToString("<html><body></body></html>");
    }

    private void UpdateCustomButtons()
    {
        _btnClearCustom.Enabled = _customXmlPath is not null || _customXsltPath is not null;
        _btnRenderCustom.Enabled = _customXmlPath is not null && _customXsltPath is not null;
    }

    private async Task RunCustomXsltRenderAsync()
    {
        if (_customXmlPath is null || _customXsltPath is null) return;

        _btnRenderCustom.Enabled = false;
        try
        {
            var xmlPath = _customXmlPath;
            var xsltPath = _customXsltPath;
            var sw = Stopwatch.StartNew();

            var html = await Task.Run(() =>
            {
                var xml = File.ReadAllText(xmlPath, Encoding.UTF8);
                var xslt = File.ReadAllText(xsltPath, Encoding.UTF8);
                return _htmlPreviewService.RenderCustomXslt(xml, xslt);
            });
            sw.Stop();

            _lastCustomHtml = html;
            _lblCustomResultInfo.Text = $"{Path.GetFileName(xmlPath)} + {Path.GetFileName(xsltPath)} · {sw.ElapsedMilliseconds} ms";
            _btnSaveCustomHtml.Enabled = true;
            _btnOpenCustomBrowser.Enabled = true;

            if (_webCustomPreviewReady) _webCustomPreview.NavigateToString(html);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "HTML Dönüştürme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _btnRenderCustom.Enabled = _customXmlPath is not null && _customXsltPath is not null;
        }
    }

    private void SaveHtmlToFile(string? html, string? baseName)
    {
        if (string.IsNullOrWhiteSpace(html)) return;
        var suggested = Path.GetFileNameWithoutExtension(baseName ?? "belge") + ".html";
        using var dlg = new SaveFileDialog { FileName = suggested, Filter = "HTML Dosyası (*.html)|*.html" };
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            File.WriteAllText(dlg.FileName, html, new UTF8Encoding(false));
        }
    }

    private void OpenHtmlInBrowser(string? html)
    {
        if (string.IsNullOrWhiteSpace(html)) return;
        var tempHtml = Path.Combine(Path.GetTempPath(), $"BelgeDogrula_Preview_{Guid.NewGuid():N}.html");
        File.WriteAllText(tempHtml, html, new UTF8Encoding(false));
        Process.Start(new ProcessStartInfo(tempHtml) { UseShellExecute = true });
    }
}
