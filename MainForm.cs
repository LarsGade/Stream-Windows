using LibVLCSharp.Shared;
using LibVLCSharp.WinForms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;

namespace IPTVPlayer;

public sealed class MainForm : Form, IMessageFilter
{
    private static readonly HttpClient SharedHttpClient = new() { Timeout = Timeout.InfiniteTimeSpan };
    private const string EpgSourceKeySeparator = "\u001F";
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int WmSetRedraw = 0x000B;
    private const int EmSetRect = 0x00B3;
    private const int WmLButtonDown = 0x0201;
    private const int WmRButtonDown = 0x0204;
    private const int WmMButtonDown = 0x0207;
    private const int DtmGetMonthCal = 0x1008;
    private const string SingleRecordingPlaybackRequiredMessage = "Den kanal, du optager på, skal afspille, mens der optages. Derfor kan du kun optage ét program ad gangen.";
    private const string RecordingPlaybackChangeMessage = "Optagelsen stopper, hvis du skifter kanal eller video.";
    private const string OverlappingRecordingMessage = "Der er allerede planlagt en optagelse i dette tidsrum. Du kan planlægge flere optagelser, så længe de ikke er samtidige.";
    private const string DefaultAppBannerFileName = "banner.png";
    private const string DefaultAppIconFileName = "ikon.ico";
    private const string DefaultStartupSplashFileName = "opstart.png";
    private const string EnglishStartupSplashFileName = "opstart-eng.png";
    private const string PlayButtonImageFileName = "play.png";
    private const string PauseButtonImageFileName = "pause.png";
    private const string StopButtonImageFileName = "stop.png";
    private const string DownloadButtonImageFileName = "download.png";
    private const string TvGuideButtonImageFileName = "guide.png";
    private const string MuteButtonImageFileName = "lydlos.png";
    private const string SoundOnButtonImageFileName = "lyd.png";
    private const string SubtitlesButtonImageFileName = "undertekster.png";
    private const string AudioTrackButtonImageFileName = "lydspor.png";
    private const string FullscreenButtonImageFileName = "fuld.png";
    private const string ExitFullscreenButtonImageFileName = "lukfuld.png";
    private const string CastButtonImageFileName = "cast2.png";
    private const string StopCastButtonImageFileName = "stopcast.png";
    private const string RecordButtonImageFileName = "optag.png";
    private const string StopRecordButtonImageFileName = "stopoptag.png";
    private const string VlcButtonImageFileName = "vlc.png";
    private const string StreamButtonImageFileName = "lukvlc.png";
    private const string MaximizeMenuImageFileName = "maksimer.png";
    private const string MenuButtonImageFileName = "menu.png";
    private const string RestoreWindowImageFileName = "minimer.png";
    private const string ClearSearchButtonImageFileName = "ryd.png";
    private const string SearchLabelImageFileName = "soeg.png";
    private const string SportStreamButtonImageFileName = "sport.png";
    private const string SidebarAddButtonImageFileName = "plus.png";
    private const string SidebarUtilitySportId = "sport";
    private const string SidebarUtilitySearchId = "search";
    private const string SidebarUtilityTvGuideId = "tvguide";
    private const string NextPictureButtonImageFileName = "frem.png";
    private const string PreviousPictureButtonImageFileName = "tilbage.png";
    private const string BackButtonImageFileName = "back.png";
    private const string SidebarChannelsImageFileName = "TV.png";
    private const string SidebarChannelsSelectedImageFileName = "tvvalgt.pngt";
    private const string SidebarMoviesImageFileName = "film.png";
    private const string SidebarMoviesSelectedImageFileName = "filmvalgt.png";
    private const string SidebarSeriesImageFileName = "serier.png";
    private const string SidebarSeriesSelectedImageFileName = "Seriervalgt.png";
    private const string SidebarLocalVideosImageFileName = "lokal.png";
    private const string SidebarLocalVideosSelectedImageFileName = "lokavalgt.png";
    private const string SidebarFavoriteChannelsImageFileName = "tvfav.png";
    private const string SidebarFavoriteMoviesImageFileName = "filmfav.png";
    private const string SidebarFavoriteSeriesImageFileName = "serierfav.png";
    private const string SlideshowButtonImageFileName = "slideshow.png";
    private const string StopSlideshowButtonImageFileName = "stopslideshow.png";

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int attributeValue, int attributeSize);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hwnd, string? pszSubAppName, string? pszSubIdList);

    [DllImport("uxtheme.dll", EntryPoint = "#133")]
    private static extern bool AllowDarkModeForWindow(IntPtr hwnd, bool allow);

    [DllImport("uxtheme.dll", EntryPoint = "#135")]
    private static extern int SetPreferredAppMode(PreferredAppMode appMode);

    [DllImport("uxtheme.dll", EntryPoint = "#136")]
    private static extern void FlushMenuThemes();

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool IsChild(IntPtr hWndParent, IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, ref NativeRect lParam);

    [DllImport("user32.dll")]
    private static extern bool HideCaret(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr SetFocus(IntPtr hWnd);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }


    private enum PreferredAppMode
    {
        Default = 0,
        AllowDark = 1,
        ForceDark = 2,
        ForceLight = 3,
        Max = 4
    }

    private enum PlaylistSourceType
    {
        Xtream,
        M3U
    }
    private readonly MenuStrip _menu = new();
    private readonly ToolStripMenuItem _settingsMenu = new("☰");
    private readonly ToolStripMenuItem _credentialsButton = new("Streamingtjeneste");
    private readonly ToolStripMenuItem _addPlaylistButton = new("Tilføj streamingtjeneste");
    private readonly ToolStripMenuItem _editPlaylistButton = new("Redigér streamingtjeneste");
    private readonly ToolStripMenuItem _refreshPlaylistMenu = new("Opdatér streamingtjeneste");
    private readonly ToolStripMenuItem _refreshPlaylistNowButton = new("Opdatér streamingtjeneste nu");
    private readonly ToolStripMenuItem _refreshPlaylistOnStartupButton = new("Opdatér ved opstart");
    private readonly ToolStripMenuItem _refreshEpgMenu = new("TV-Guide");
    private readonly ToolStripMenuItem _sportsEventsButton = new("Søg i TV-Guide");
    private readonly ToolStripMenuItem _findSportsStreamButton = new("Find sport-stream");
    private readonly ToolStripMenuItem _addEpgSourceButton = new("Tilføj TV-Guide");
    private readonly ToolStripMenuItem _editEpgSourceButton = new("Redigér TV-Guide");
    private readonly ToolStripMenuItem _refreshEpgRefreshMenu = new("Opdatér TV-Guide");
    private readonly ToolStripMenuItem _refreshEpgNowButton = new("Opdatér TV-Guide nu");
    private readonly ToolStripMenuItem _refreshEpgOnStartupButton = new("Opdatér ved opstart");
    private readonly ToolStripMenuItem _importExportSettingsMenu = new("Importér/Eksportér");
    private readonly ToolStripMenuItem _importSettingsButton = new("Importér...");
    private readonly ToolStripMenuItem _exportSettingsButton = new("Eksportér...");
    private readonly ToolStripMenuItem _epgTimezoneMenu = new("Tidszone");
    private readonly ToolStripMenuItem _epgTimezoneMinusButton = new("−1 time");
    private readonly ToolStripMenuItem _epgTimezonePlusButton = new("+1 time");
    private readonly ToolStripMenuItem _epgTimezoneCurrentLabel = new();
    private readonly ToolStripMenuItem _epgTimezoneLocationButton = new("Lokation...");
    private readonly ToolStripMenuItem _bufferSizeMenu = new("Bufferstørrelse");
    private readonly ToolStripMenuItem _bufferSizeSmallButton = new("Lille");
    private readonly ToolStripMenuItem _bufferSizeMediumButton = new("Mellem");
    private readonly ToolStripMenuItem _bufferSizeLargeButton = new("Stor");
    private readonly ToolStripMenuItem _toggleSidebarButton = new("Skjul sidebjælke");
    private readonly ToolStripMenuItem _recordingMenu = new("Optagelse og download");
    private readonly ToolStripMenuItem _scheduledRecordingsButton = new("Planlagte optagelser");
    private readonly ToolStripMenuItem _recordingFolderButton = new("Vælg mappe...");
    private readonly ToolStripMenuItem _notificationsMenu = new("Notifikationer");
    private readonly ToolStripMenuItem _expiryNotificationButton = new("3,2,1,0 dag(e) inden udløb");
    private readonly ToolStripMenuItem _testExpiryNotificationButton = new("Test notifikation");
    private readonly ToolStripMenuItem _checkExpiryButton = new("Tjek udløbsdato");
    private readonly ToolStripMenuItem _favoritesTransferMenu = new("Favoritter");
    private readonly ToolStripMenuItem _localVideosMenu = new("Lokale videoer");
    private readonly ToolStripMenuItem _localVideosEnableButton = new("Slå til");
    private readonly ToolStripMenuItem _localVideosChooseFolderButton = new("Vælg ny placering");
    private readonly ToolStripMenuItem _localPicturesMenu = new("Lokale billeder");
    private readonly ToolStripMenuItem _localPicturesEnableButton = new("Slå til");
    private readonly ToolStripMenuItem _localPicturesChooseFolderButton = new("Vælg ny placering");
    private readonly ToolStripMenuItem _importFavoritesButton = new("Importer...");
    private readonly ToolStripMenuItem _exportFavoritesButton = new("Eksporter...");
    private readonly ToolStripMenuItem _clearFavoritesMenu = new("Ryd favoritter");
    private readonly ToolStripMenuItem _clearChannelFavoritesButton = new("TV");
    private readonly ToolStripMenuItem _clearMovieFavoritesButton = new("Film");
    private readonly ToolStripMenuItem _clearSeriesFavoritesButton = new("Serier");
    private readonly ToolStripMenuItem _compactFavoritesViewButton = new("Kompaktvisning");
    private readonly ToolStripMenuItem _showCurrentProgramInFavoritesButton = new("Vis aktuel udsendelse");
    private readonly ToolStripMenuItem _autoPlayNextEpisodeButton = new("Afspil automatisk næste episode");
    private readonly ToolStripMenuItem _hideMenu = new("Skjul");
    private readonly ToolStripMenuItem _hideCategoriesButton = new("Skjul kategorier");
    private readonly ToolStripMenuItem _hideTabsButton = new("Skjul faner");
    private readonly ToolStripMenuItem _hideChannelLogosButton = new("Skjul kanallogoer");
    private readonly ToolStripMenuItem _showLogoScreenButton = new("Vis logoskærm");
    private readonly ToolStripMenuItem _simpleTabsButton = new("Simple faner");
    private readonly ToolStripMenuItem _resetWatchedEpisodesButton = new("Nulstil sete");
    private readonly ToolStripMenuItem _subtitleDefaultsMenu = new("Undertekster");
    private readonly ToolStripMenuItem _audioDefaultsMenu = new("Lydspor");
    private readonly ToolStripMenuItem _showChannelsTabButton = new("Vis Kanaler");
    private readonly ToolStripMenuItem _showMoviesTabButton = new("Vis Film");
    private readonly ToolStripMenuItem _showSeriesTabButton = new("Vis Serier");
    private readonly ToolStripMenuItem _appIconButton = new("App-ikon");
    private readonly ToolStripMenuItem _appLogoButton = new("App-banner");
    private readonly ToolStripMenuItem _clearCacheButton = new("Ryd cache");
    private readonly ToolStripMenuItem _refreshAllButton = new("Opdatér alt");
    private readonly ToolStripMenuItem _resetAppButton = new("Nulstil app");
    private readonly ToolStripMenuItem _favoriteButton = new("Tilføj favorit");
    private readonly ToolStripMenuItem _downloadButton = new("Download");
    private readonly ToolStripMenuItem _startupTabMenu = new("Startfane");
    private readonly ToolStripMenuItem _playOnStartupButton = new("Afspil seneste ved opstart");
    private readonly ToolStripMenuItem _startupSplashMenu = new("Opstartsskærm");
    private readonly ToolStripMenuItem _startupSplashEnabledButton = new("Vis opstartsbillede");
    private readonly ToolStripMenuItem _showAppBannerButton = new("Vis banner");
    private readonly ToolStripMenuItem _startupSplashImageButton = new("Vælg billede...");
    private readonly ToolStripMenuItem _startupSplashUseDefaultButton = new("Brug standard");
    private readonly ToolStripMenuItem _languageMenu = new("App-sprog/App-language");
    private readonly ToolStripMenuItem _languageDanishButton = new("Dansk");
    private readonly ToolStripMenuItem _languageEnglishButton = new("English");
    private readonly ToolStripMenuItem _windowsViewMenu = new("Windows-visning");
    private readonly ToolStripMenuItem _openWithWindowsButton = new("Åbn med Windows");
    private readonly ToolStripMenuItem _minimizeCloseToTrayButton = new("Minimer/Luk til meddelelsesområde");
    private readonly ToolStripMenuItem _openMinimizedButton = new("Åbn minimeret");
    private readonly ToolStripMenuItem _trayOnlyButton = new("Vis kun i meddelelsesområdet");
    private readonly ToolStripMenuItem _startupChannels = new("TV");
    private readonly ToolStripMenuItem _startupMovies = new("Film");
    private readonly ToolStripMenuItem _startupSeries = new("Serier");
    private readonly ToolStripMenuItem _startupLocalVideos = new("Lokale videoer");
    private readonly ToolStripMenuItem _startupFavorites = new("Favoritter");
    private readonly ToolStripMenuItem _startupFavoritesChannels = new("TV");
    private readonly ToolStripMenuItem _startupFavoritesMovies = new("Film");
    private readonly ToolStripMenuItem _startupFavoritesSeries = new("Serier");
    private readonly Label _searchLabel = new();
    private readonly Panel _frontSearchBoxHost = new();
    private readonly TextBox _frontSearchBox = new();
    private readonly Label _frontSearchPlaceholderLabel = new();
    private readonly Button _clearSearchButton = new();
    private readonly Label _clearSearchIcon = new();
    private readonly Button _headerMenuButton = new BorderlessButton();
    private readonly LinkLabel _activeRecordingsStatusLink = new();
    private readonly Label _activeRecordingsStatusDot = new();
    private readonly FlowLayoutPanel _activeRecordingsStatusPanel = new();
    private Control? _searchBar;

    private readonly SplitContainer _layout = new();
    private readonly TableLayoutPanel _sidebarNav = new();
    private readonly Label _sidebarSeparator = new();
    private readonly HiddenTabControl _tabs = new();
    private readonly ListBox _channelsList = new();
    private readonly ListBox _moviesList = new();
    private readonly ListBox _seriesList = new();
    private readonly ListBox _favoritesSimpleList = new FlickerFreeListBox();
    private readonly ListBox _seriesSeasonsList = new();
    private readonly ListBox _seriesEpisodesList = new();
    private readonly ListBox _channelCategoriesList = new();
    private readonly ListBox _localVideosList = new();
    private readonly Button _localVideosBackButton = new();
    private readonly ListBox _localPicturesList = new();
    private readonly Button _localPicturesBackButton = new();
    private readonly SplitContainer _channelsTabSplit = new();
    private readonly SplitContainer _seriesTabSplit2 = new();
    private readonly SplitContainer _seriesTabSplit3 = new();
    private readonly DataGridView _favoritesGrid = new();
    private readonly ContextMenuStrip _channelContextMenu = new();
    private readonly ContextMenuStrip _downloadContextMenu = new();
    private readonly ContextMenuStrip _seriesContextMenu = new();
    private readonly ContextMenuStrip _localVideosContextMenu = new();
    private readonly ToolStripMenuItem _playChannelContextMenuItem = new("Afspil");
    private readonly ToolStripMenuItem _playMovieContextMenuItem = new("Afspil");
    private readonly ToolStripMenuItem _playSeriesContextMenuItem = new("Afspil");
    private readonly ToolStripMenuItem _playLocalVideoContextMenuItem = new("Afspil");
    private readonly ContextMenuStrip _recordButtonContextMenu = new();
    private readonly ToolStripMenuItem _recordButtonContextMenuItem = new("Optag");
    private readonly ToolStripMenuItem _addChannelCategoryToFavoritesMenuItem = new("Tilføj alle til favoritter");
    private readonly ContextMenuStrip _favoriteChannelListContextMenu = new();
    private readonly ToolStripMenuItem _toggleMovieFavoriteMenuItem = new("Tilføj til favoritter");
    private readonly ToolStripMenuItem _addMovieCategoryToFavoritesMenuItem = new("Tilføj alle til favoritter");
    private readonly ToolStripMenuItem _toggleSeriesFavoriteMenuItem = new("Tilføj til favoritter");
    private readonly ToolStripMenuItem _addSeriesCategoryToFavoritesMenuItem = new("Tilføj alle til favoritter");
    private readonly ContextMenuStrip _favoritesContextMenu = new();
    private readonly ContextMenuStrip _favoriteTimelineContextMenu = new();
    private readonly ToolStripMenuItem _toggleFavoriteMenuItem = new("Tilføj til favoritter");
    private readonly ToolStripMenuItem _seriesDownloadMenuItem = new("Download");
    private readonly ToolStripMenuItem _seriesDownloadAllMenuItem = new("Download alle episoder");
    private readonly ToolStripMenuItem _showFavoriteEpgMenuItem = new("TV-Guide");
    private readonly ToolStripMenuItem _showFavoriteTimelineEpgMenuItem = new("TV-Guide");
    private readonly ToolStripMenuItem _insertFavoriteEpgMenuItem = new("Indsæt TV-Guide");
    private readonly ToolStripMenuItem _resetFavoriteEpgMenuItem = new("Nulstil TV-Guide");
    private readonly ToolStripMenuItem _showFavoriteOriginalNameMenuItem = new("Se originalt navn");
    private readonly ToolStripMenuItem _showFavoriteTimelineOriginalNameMenuItem = new("Se originalt navn");
    private readonly ToolStripMenuItem _setFavoriteImageMenuItem = new("Kanalbillede...");
    private readonly ToolStripMenuItem _removeFavoriteImageMenuItem = new("Fjern kanalbillede");
    private readonly ToolStripMenuItem _setFavoriteTimelineImageMenuItem = new("Kanalbillede...");
    private readonly ToolStripMenuItem _removeFavoriteTimelineImageMenuItem = new("Fjern kanalbillede");
    private readonly ToolStripMenuItem _showChannelEpgMenuItem = new("TV-Guide");
    private readonly Label _epgWindowLabel = new();
    private readonly Label _clockLabel = new FlickerFreeLabel();
    private readonly Label _dateLabel = new FlickerFreeLabel();
    private readonly PictureBox _restoreWindowImageButton = new();
    private readonly Button _restoreWindowButton = new();
    private readonly Panel _appLogoHost = new();
    private readonly PictureBox _appLogoBox = new();
    private readonly PictureBox _expiryWarningImageBox = new();
    private readonly Panel _epgTimelineScroll = new();
    private readonly Panel _epgChannelsPanel = new();
    private readonly TableLayoutPanel _epgTimelineContent = new();
    private readonly FlowLayoutPanel _epgChannelRows = new();
    private readonly FlowLayoutPanel _epgProgramRows = new();
    private readonly HScrollBar _epgHorizontalScroll = new();
    private readonly VScrollBar _epgVerticalScroll = new();
    private readonly Button _epgBackButton = new();
    private readonly Button _epgForwardButton = new();
    private readonly Button _channelsBackButton = new();
    private readonly Button _seriesBackButton = new();
    private readonly Button _channelsPrevPageButton = new();
    private readonly Button _channelsNextPageButton = new();
    private readonly Label _channelsPageLabel = new();
    private readonly Button _moviesPrevPageButton = new();
    private readonly Button _moviesNextPageButton = new();
    private readonly Label _moviesPageLabel = new();
    private readonly Button _seriesPrevPageButton = new();
    private readonly Button _seriesNextPageButton = new();
    private readonly Label _seriesPageLabel = new();
    private readonly Button _favoritesPrevPageButton = new();
    private readonly Button _favoritesNextPageButton = new();
    private readonly Label _favoritesPageLabel = new();
    private readonly System.Windows.Forms.Timer _clockTimer = new();
    private readonly System.Windows.Forms.Timer _searchDebounceTimer = new();
    private readonly System.Windows.Forms.Timer _epgScrollAnimationTimer = new();
    private readonly System.Windows.Forms.Timer _stateSaveDebounceTimer = new();
    private readonly System.Windows.Forms.Timer _startupNetworkRetryTimer = new();
    private readonly System.Windows.Forms.Timer _playbackLayoutRefreshTimer = new();
    private readonly ToolTip _epgProgramToolTip = new();
    private bool _frontSearchPlaceholderHiddenByClick;

    private readonly Panel _videoHost = new FlickerFreePanel();
    private readonly Panel _videoSurfacePanel = new FlickerFreePanel();
    private readonly VideoView _videoView = new();
    private readonly PictureBox _screenImageBox = new();
    private readonly PictureBox _castImageBox = new();
    private readonly Panel _sportsBrowserPanel = new();
    private readonly WebView2 _sportsBrowser = new();
    private readonly Button _sportsBrowserCloseButton = new();
    private readonly RichTextBox _statusLabel = new NonSelectableStatusRichTextBox();
    private readonly ProgressBar _downloadProgressBar = new();
    private readonly Label _downloadProgressLabel = new();
    private readonly Button _cancelDownloadButton = new();
    private readonly TableLayoutPanel _downloadProgressRow = new();
    private readonly ProgressBar _downloadDialogProgressBar = new();
    private readonly Label _downloadDialogProgressLabel = new();
    private readonly Button _downloadDialogMinimizeButton = new();
    private readonly Button _downloadDialogCancelButton = new();
    private readonly Button _downloadDialogClearButton = new();
    private readonly Button _downloadMinimizedButton = new BorderlessIconButton();
    private readonly FlowLayoutPanel _downloadListPanel = new();
    private readonly List<DownloadListEntry> _downloadListEntries = [];
    private readonly Queue<DownloadQueueItem> _downloadQueue = new();
    private DownloadListEntry? _selectedDownloadEntry;
    private DownloadListEntry? _activeDownloadEntry;
    private Form? _downloadProgressDialog;
    private bool _closingDownloadProgressDialog;
    private bool _downloadPaused;
    private bool _downloadDialogHiddenByUser;
    private bool _downloadQueueProcessing;
    private readonly Panel _playerControls = new FlickerFreePanel();
    private readonly FlowLayoutPanel _playbackButtonsFlow = new FlickerFreeFlowLayoutPanel();
    private readonly Panel _playbackButtonsContainer = new FlickerFreePanel();
    private readonly Button _subtitleButton = new ReadableDisabledButton();
    private readonly Button _audioButton = new ReadableDisabledButton();
    private readonly Button _recordButton = new ReadableDisabledButton();
    private readonly Label _recordButtonIndicatorLabel = new();
    private readonly Button _tvGuideButton = new ReadableDisabledButton();
    private readonly Button _seeLiveButton = new ReadableDisabledButton();
    private readonly Button _playPauseButton = new ReadableDisabledButton();
    private readonly Dictionary<string, Image> _buttonImages = new(StringComparer.OrdinalIgnoreCase);
    private readonly Button _stopPlaybackButton = new ReadableDisabledButton();
    private readonly Button _fullscreenButton = new ReadableDisabledButton();
    private readonly Button _castButton = new ReadableDisabledButton();
    private readonly Button _vlcButton = new ReadableDisabledButton();
    private readonly TableLayoutPanel _volumePanel = new();
    private readonly DotSlider _volumeSlider = new() { ShowFilledTrack = true };
    private readonly Label _volumePercentLabel = new();
    private readonly Button _muteButton = new ReadableDisabledButton();
    private readonly DotSlider _progressSlider = new() { ShowFilledTrack = true };
    private readonly Label _progressLabel = new();
    private readonly TableLayoutPanel _progressRow = new();
    private readonly System.Windows.Forms.Timer _playbackTimer = new();
    private readonly System.Windows.Forms.Timer _fullscreenControlsHideTimer = new();
    private readonly System.Windows.Forms.Timer _fullscreenPointerPollTimer = new();
    private readonly System.Windows.Forms.Timer _playbackPointerPollTimer = new();
    private readonly System.Windows.Forms.Timer _playbackSingleClickTimer = new();
    private readonly System.Windows.Forms.Timer _statusResetTimer = new();
    private readonly System.Windows.Forms.Timer _expiryWarningImageTimer = new();
    private readonly System.Windows.Forms.Timer _expiryPopupTimer = new();
    private readonly Panel _expiryPopupPanel = new();
    private readonly Label _expiryPopupLabel = new();
    private readonly Button _expiryPopupCloseButton = new();
    private readonly Panel _inAppDialogOverlay = new();
    private readonly Panel _inAppDialogHost = new();
    private readonly ToolTip _playlistItemToolTip = new();
    private readonly Form _playbackHoverMenu = new();
    private readonly Label _playbackHoverMenuLabel = new();
    private readonly Dictionary<Control, Func<string>> _playbackHoverTextProviders = new();
    private readonly HashSet<Control> _playbackHoverParents = new();
    private readonly NotifyIcon _notifyIcon = new();
    private readonly ContextMenuStrip _notifyIconMenu = new();
    private readonly HashSet<ComboBox> _darkComboBoxes = [];
    private readonly HashSet<DateTimePicker> _darkDateTimePickers = [];
    private readonly HashSet<ListView> _darkListViews = [];
    private readonly HashSet<ContextMenuStrip> _registeredContextMenus = [];
    private readonly ToolStripMenuItem _exitStreamTrayButton = new("Luk Stream");

    private readonly LibVLC _libVlc;
    private readonly MediaPlayer _mediaPlayer;

    private PlaylistProfile? _activeProfile;
    private readonly List<PlaylistProfile> _playlistProfiles = [];
    private readonly List<TvGuideSource> _tvGuideSources = [];
    private readonly HashSet<string> _refreshPlaylistOnStartupSourceKeys = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _refreshEpgOnStartupKeys = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, PlaylistProfile> _seriesProfileByUrl = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<PlaylistItem> _allChannels = [];
    private readonly List<PlaylistItem> _allMovies = [];
    private readonly List<PlaylistItem> _allSeries = [];
    private readonly List<PlaylistItem> _favorites = [];
    private readonly Dictionary<string, string> _epgCache = [];
    private readonly Dictionary<string, List<EpgEntry>> _epgEntriesByChannel = [];
    private readonly Dictionary<string, string> _epgChannelAliases = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<int, string> _favoriteEpgOverrides = [];
    private readonly Dictionary<string, FavoriteChannelImage> _favoriteChannelImages = [];
    private readonly Dictionary<string, Image> _favoriteChannelImageCache = [];
    private readonly Dictionary<string, Image> _playlistChannelLogoCache = [];
    private readonly HashSet<string> _playlistChannelLogoLoadsInProgress = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _playlistChannelLogoLock = new();
    private readonly Dictionary<string, FavoriteProgramInfo> _favoriteCurrentProgramTitleCache = [];
    private bool _epgLoadedFromUrl;
    private bool _epgRefreshInProgress;
    private bool _playlistRefreshInProgress;

    private Form? _fullscreenForm;
    private Control? _videoOriginalParent;
    private Control? _playerControlsOriginalParent;
    private Control? _fullscreenSurfaceControl;
    private bool _fullscreenCursorHidden;
    private DateTime _fullscreenControlsLastShownUtc = DateTime.MinValue;
    private FullscreenShortcutMessageFilter? _fullscreenShortcutMessageFilter;
    private int _videoOriginalChildIndex = -1;
    private int _playerControlsOriginalChildIndex = -1;
    private bool _darkMode = true;
    private bool _simpleMode;
    private bool _splitConfigured;
    private const int MinimumVideoPanelWidth = 620;
    private readonly string _stateFilePath;
    private string _startupTab = "Favoritter";
    private string _favoritesSubTab = "Kanaler";
    private string _startupFavoritesSubTab = "Kanaler";
    private int _activeChannelFavoriteList = 1;
    private readonly Dictionary<string, RendererItem> _renderers = [];
    private readonly List<RendererDiscoverer> _rendererDiscoverers = [];
    private readonly Dictionary<string, ScheduledRecording> _scheduledRecordings = [];
    private readonly HashSet<string> _hiddenCategoryIds = [];
    private readonly HashSet<string> _hiddenMovieCategories = [];
    private readonly HashSet<string> _hiddenSeriesCategories = [];
    private readonly Dictionary<string, List<PlaylistItem>> _seriesEpisodesBySeason = [];
    private readonly Dictionary<string, Dictionary<string, List<PlaylistItem>>> _seriesSeasonsCache = [];
    private string? _activeChannelCategoryId;
    private string? _activeChannelCategorySourceKey;
    private PlaylistItem? _activeSeriesItem;
    private string? _activeSeriesSeason;
    private BrowserMode _channelBrowserMode = BrowserMode.Root;
    private BrowserMode _seriesBrowserMode = BrowserMode.Root;
    private int _channelsPageIndex;
    private int _moviesPageIndex;
    private int _seriesPageIndex;
    private int _favoritesPageIndex;
    private int _channelsRootPageBeforeDrilldown;
    private int _seriesRootPageBeforeDrilldown;
    private int _seriesSeasonsPageBeforeDrilldown;
    private const int PageSize = 50;
    private bool _epgEnabled = false;
    private bool _showCurrentProgramInFavorites = true;
    private bool _compactFavoritesView;
    private bool _hideChannelLogos;
    private bool _showAppBanner = true;
    private Color _placeholderAndCreditText = PlaceholderAndCreditText;
    private readonly Panel _favoritesSimpleHost = new();
    private TableLayoutPanel? _clockPanel;
    private readonly HiddenTabControl _favoritesSubTabs = new();
    private readonly TableLayoutPanel _tabHost = new();
    private readonly TableLayoutPanel _mainTabsRow = new();
    private readonly Button _channelsTabButton = new();
    private readonly Button _moviesTabButton = new();
    private readonly Button _seriesTabButton = new();
    private readonly Button _localVideosTabButton = new();
    private readonly Button _localPicturesTabButton = new();
    private readonly Button _favoritesTabButton = new();
    private readonly Button _sidebarSportStreamButton = new();
    private readonly Button _sidebarTvGuideSearchButton = new();
    private readonly Button _sidebarTvGuideButton = new();
    private readonly Button _sidebarAddButton = new();
    private readonly ContextMenuStrip _sidebarAddMenu = new();
    private readonly List<string> _sidebarUtilityButtonOrder = [SidebarUtilitySportId, SidebarUtilitySearchId, SidebarUtilityTvGuideId];
    private readonly HashSet<string> _hiddenSidebarUtilityButtons = [];
    private string? _draggedSidebarUtilityButtonId;
    private Point _sidebarUtilityDragStartPoint;
    private readonly TableLayoutPanel _favoritesSubTabsRow = new();
    private readonly Button _favoriteChannelsSubTabButton = new();
    private readonly Button _favoriteMoviesSubTabButton = new();
    private readonly Button _favoriteSeriesSubTabButton = new();
    private readonly TableLayoutPanel _favoritesEpgHost = new();
    private const int SidebarNavWidth = 96;
    private const int SidebarNavButtonHeight = 72;
    private const float SidebarIconScale = 1.8f;
    private TabPage? _channelsTabPage;
    private TabPage? _moviesTabPage;
    private TabPage? _seriesTabPage;
    private TabPage? _localVideosTabPage;
    private TabPage? _localPicturesTabPage;
    private TabPage? _favoritesTabPage;
    private bool _showChannelsTab = true;
    private bool _showMoviesTab = true;
    private bool _showSeriesTab = true;
    private bool _hideTabsShowFavoritesOnly;
    private bool _showLogoScreen = true;
    private bool _simpleTabs = true;
    private bool _sidebarNavExpanded = true;
    private bool _localVideosEnabled;
    private bool _suppressLocalVideosToggle;
    private string? _localVideosFolderPath;
    private string? _activeLocalVideosFolderPath;
    private bool _localPicturesEnabled;
    private bool _suppressLocalPicturesToggle;
    private string? _localPicturesFolderPath;
    private string? _activeLocalPicturesFolderPath;
    private readonly PictureBox _localPictureViewer = new();
    private readonly Button _localPicturePreviousButton = new ReadableDisabledButton();
    private readonly Button _localPictureNextButton = new ReadableDisabledButton();
    private readonly Button _localPictureSlideshowButton = new ReadableDisabledButton();
    private string? _currentLocalPicturePath;
    private List<string> _currentLocalPictureFiles = [];
    private Form? _localPictureFullscreenForm;
    private PictureBox? _localPictureFullscreenBox;
    private readonly System.Windows.Forms.Timer _localPictureFullscreenControlsHideTimer = new();
    private readonly System.Windows.Forms.Timer _localPictureSlideshowTimer = new();
    private bool _localPictureSlideshowActive;
    private bool _localPictureSlideshowPaused;
    private bool _sidebarHidden;
    private int _epgTimeOffsetHours;
    private string? _appTimeZoneId;
    private string? _appTimeZoneLocation;
    private List<TrackOption> _subtitleTracks = [];
    private List<TrackOption> _audioTracks = [];
    private int _epgNowLineX = -1;
    private DateTime _epgTimelineStartUtc;
    private int _epgPixelsPerMinute = 8;
    private int _epgRowHeight = 64;
    private int _epgVisibleRowCount;
    private DateTime _lastFullscreenToggleUtc = DateTime.MinValue;
    private Point _lastFullscreenPointerPosition = Point.Empty;
    private DateTime _lastPlaybackClickUtc = DateTime.MinValue;
    private Point _lastPlaybackClickPosition = Point.Empty;
    private bool _lastPlaybackLeftButtonDown;
    private FormWindowState _lastWindowState = FormWindowState.Maximized;
    private DateTime _suppressPlaybackPointerInputUntilUtc = DateTime.MinValue;
    private bool _playbackWindowHasShortcutFocus;
    private bool _livePlaybackBehindLiveEdge;
    private bool _mutedForInstantPause;
    private DateTime _suppressLiveAutoRestartUntilUtc;
    private DateTime _lastLiveAutoRestartUtc;
    private bool _isMuted;
    private int _lastNonZeroVolume = VolumePercentMaximum;
    private bool _isClosing;
    private bool _resettingApp;
    private bool _suppressPlaybackEventsForRestart;
    private bool _isScrubbing;
    private bool _isSeekableContent;
    private CancellationTokenSource? _downloadCancellationTokenSource;
    private readonly CancellationTokenSource _appShutdownCancellation = new();
    private readonly List<LiveRecordingSession> _activeLiveRecordings = [];
    private PlaylistItem? _currentPlayingItem;
    private Process? _vlcProcess;
    private PlaylistItem? _vlcPlaybackItem;
    private bool _suppressPlaybackControlLayout;
    private int _playbackControlRedrawSuspendCount;
    private PlaylistItem? _lastPlayedItemFromState;
    private PlaylistItem? _lastPlayableItem;
    private string? _appIconIcoBase64;
    private Icon? _appIcon;
    private string? _appLogoPngBase64;
    private Image? _appLogoImage;
    private string? _activeRendererName;
    private Media? _localPictureCastMedia;
    private GoogleCastPictureSender? _localPictureGoogleCastSender;
    private readonly Dictionary<string, GoogleCastDevice> _localPictureCastDevices = new(StringComparer.OrdinalIgnoreCase);
    private string? _localPictureCastVideoPath;
    private TcpListener? _localPictureCastServer;
    private CancellationTokenSource? _localPictureCastServerCts;
    private int _localPictureCastServerPort;
    private string? _localPictureCastServerPath;
    private readonly object _localPictureCastServerLock = new();
    private int _statusMessageToken;
    private int _statusResetToken;
    private string _recordingsFolderPath;
    private bool _showStartupSplash = true;
    private AppLanguage _appLanguage = AppLanguage.Danish;
    private bool _refreshAllPlaylistsOnStartup;
    private bool _refreshAllEpgOnStartup = true;
    private bool _showExpiryNotifications = true;
    private string? _startupSplashImagePath;
    private bool _startupFlowCompleted;
    private bool _playOnStartup = true;
    private bool _stopRequestedByUser;
    private PlaylistItem? _selectedFavoriteTimelineItem;
    private readonly Button _favoritesSeriesBackButton = new();
    private int _favoriteSeriesNavigationLevel;
    private PlaylistItem? _activeFavoriteSeriesItem;
    private string? _activeFavoriteSeriesSeason;
    private readonly Dictionary<string, List<PlaylistItem>> _favoriteSeriesEpisodesBySeason = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _watchedEpisodeKeys = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, long> _episodePlaybackPositions = new(StringComparer.OrdinalIgnoreCase);
    private DateTime _lastEpisodeProgressSaveUtc = DateTime.MinValue;
    private bool _pendingFavoritePlayback;
    private bool _currentPlaybackFromFavorites;
    private PlaylistItem? _pendingResumeItem;
    private long _pendingResumePositionMs;
    private bool _autoPlayNextEpisode = true;
    private bool _openWithWindows;
    private bool _minimizeCloseToTray;
    private bool _openMinimized;
    private bool _trayOnly;
    private bool _allowExitFromTray;
    private readonly bool _startedWithWindows;
    private bool _windowsViewStartupApplied;
    private FormWindowState _windowStateBeforeNotificationArea = FormWindowState.Maximized;
    private bool _pendingStartupPlaylistRefresh;
    private bool _pendingStartupEpgRefresh;
    private string _defaultChannelSubtitle = "Ingen";
    private string _defaultMovieSubtitle = "Dansk";
    private string _defaultSeriesSubtitle = "Dansk";
    private string _defaultMovieAudio = "Dansk";
    private string _defaultSeriesAudio = "Dansk";
    private int _favoritesSimpleDragIndex = -1;
    private int _favoritesSimpleDragInsertIndex = -1;
    private int _favoritesSimplePlayButtonHoverIndex = -1;
    private bool _suppressFavoritesSubTabChanged;
    private bool _isLoadingState;
    private bool _suppressStatusTextChanged;
    private Point _favoritesSimpleDragStartPoint;
    private int _favoritesGridDragIndex = -1;
    private int _favoritesGridDragInsertIndex = -1;
    private Point _favoritesGridDragStartPoint;
    private string? _seriesSearchTermBeforeDrilldown;

    private string ActiveFavoritesTab => _tabs.SelectedTab?.Text == "Favoritter" ? _favoritesSubTab : "Kanaler";
    private bool _isBuildingEpgTimeline;
    private int _favoritesRefreshVersion;
    private int _epgSmoothScrollTarget;
    private readonly Label _developerLabel = new();
    private readonly TableLayoutPanel _rootLayout = new();
    private readonly Panel _footerPanel = new();
    private readonly Dictionary<ListBox, (int Count, int Width)> _listWidthCache = [];
    private readonly Dictionary<ListBox, int> _hoveredListIndexes = [];
    private BufferSizePreset _bufferSizePreset = BufferSizePreset.Medium;
    private static readonly Color DarkSurface = Color.FromArgb(20, 22, 28);
    private static readonly Color DarkPanel = Color.FromArgb(28, 31, 38);
    private static readonly Color DarkInput = Color.FromArgb(35, 39, 46);
    private static readonly Color DarkBorder = Color.FromArgb(64, 71, 84);
    private static readonly Color DarkAccent = Color.FromArgb(32, 69, 131);
    private static readonly Color DarkAccentHover = Color.FromArgb(44, 87, 158);
    private static readonly Color DarkFavoriteAccent = Color.FromArgb(32, 69, 131);
    private static readonly Color DarkFavoriteAccentHover = Color.FromArgb(44, 87, 158);
    private static readonly Color LightFavoriteAccent = Color.FromArgb(32, 69, 131);
    private static readonly Color DarkFavoriteSelection = Color.FromArgb(64, 64, 64);
    private static readonly Color LightFavoriteSelection = Color.FromArgb(64, 64, 64);
    private static readonly Color DarkText = Color.FromArgb(240, 244, 252);
    private static readonly Color MutedText = Color.FromArgb(128, 128, 128);
    private static readonly Color PlaceholderAndCreditText = Color.FromArgb(87, 87, 87);
    private static readonly JsonSerializerOptions JsonWriteOptions = new() { WriteIndented = true };
    private const string CleanListFrameTag = "clean-list-frame";
    private const int FavoritePlayButtonWidth = 69;
    private const int FavoriteNowPlayingButtonWidth = 92;
    private const int FavoriteRestartButtonWidth = 132;
    private const int FavoritePlayButtonHorizontalMargin = 8;
    private const int FavoriteChannelImageSize = 38;
    private const int FavoriteChannelImageMargin = 6;
    private const int FavoriteTimelineMinChannelLabelWidth = 160;
    private const int FavoriteTimelineChannelTextHorizontalPadding = 12;
    private const int FavoriteSimpleListMinWidth = 220;
    private const int ListHorizontalPadding = 24;
    private const int FavoriteListHorizontalPadding = 5;
    private const int MainTabSlotWidth = 144;
    private const int MainTabSlotCount = 4;
    private const string PlayIconText = "Afspil";
    private const string PauseIconText = "Pause";
    private const int VolumePercentMinimum = 0;
    private const int VolumePercentMaximum = 100;
    private const int MediaPlayerVolumeMaximum = 200;
    private const int DefaultVolumePercent = 50;
    private const int PlaybackControlButtonMinWidth = 86;
    private const int PlaybackControlButtonGap = 6;
    private const int PlaybackControlBottomSafePadding = 14;
    private const int FullscreenControlsAutoHideMilliseconds = 4000;
    private const int DownloadProgressBarWidth = 220;
    private static readonly Size PlaybackIconButtonSize = new(PlaybackControlButtonMinWidth, 40);
    private static readonly Size AppLogoDisplaySize = new(360, 60);
    private const int AppLogoClockReservedWidth = 120;
    private const int AppLogoHorizontalPadding = 16;
    private const int ExpiryWarningClockGap = 8;
    private const int SearchMenuColumnWidth = 64;
    private const int HeaderMenuIconButtonSize = 28;
    private const int RestoreWindowIconLeftAlignmentOffset = 0;
    private const int SearchIconSize = 28;
    private const int SearchExpandButtonColumnWidth = PlaybackControlButtonMinWidth;
    private const int SearchLabelColumnWidth = 0;
    private const int SearchClearButtonColumnWidth = 0;
    private const int SearchClearButtonRightAlignmentInset = 0;
    private const int SearchBoxHeight = 32;
    private const int SearchControlsTopMargin = 16;
    private const float SearchTextFontScale = 1.1f;
    private const int HeaderMenuSidebarAlignmentNudgeLeft = 20;
    private const int SearchBoxLeftInset = 12;
    private const int PlayIconVerticalOffset = 0;
    private const int FavoritePlayIconVerticalOffset = 0;

    private enum BrowserMode
    {
        Root,
        Child
    }

    private enum BufferSizePreset
    {
        Small,
        Medium,
        Large
    }

    private enum AppLanguage
    {
        Danish,
        English
    }

    public MainForm(bool startedWithWindows = false)
    {
        _startedWithWindows = startedWithWindows;
        Text = "Stream";
        ShowIcon = true;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        MinimizeBox = true;
        AutoScaleMode = AutoScaleMode.Dpi;
        Width = 1440;
        Height = 900;
        WindowState = FormWindowState.Maximized;
        Opacity = 0;
        MinimumSize = new Size(1280, 620);
        Application.AddMessageFilter(this);
        RegisterAppContextMenus();

        Core.Initialize();
        _libVlc = new LibVLC();
        _mediaPlayer = new MediaPlayer(_libVlc);
        ConfigureVideoFitMode();
        var appDataFolder = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        _stateFilePath = Path.Combine(
            appDataFolder,
            "Stream",
            "appstate.json");
        MigrateLegacyStateFile(
            Path.Combine(appDataFolder, "StreetStream", "appstate.json"),
            _stateFilePath);
        MigrateLegacyStateFile(
            Path.Combine(appDataFolder, "GadeStream", "appstate.json"),
            _stateFilePath);
        MigrateLegacyStateFile(
            Path.Combine(appDataFolder, "GADE Streaming", "appstate.json"),
            _stateFilePath);
        MigrateLegacyStateFile(
            Path.Combine(appDataFolder, "Streamy", "appstate.json"),
            _stateFilePath);
        MigrateLegacyStateFile(
            Path.Combine(appDataFolder, "IPTVPlayer", "appstate.json"),
            _stateFilePath);
        _recordingsFolderPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
            "Stream Optagelser");

        _stateSaveDebounceTimer.Interval = 750;
        _stateSaveDebounceTimer.Tick += (_, _) =>
        {
            _stateSaveDebounceTimer.Stop();
            SaveState();
        };
        _startupNetworkRetryTimer.Interval = 15000;
        _startupNetworkRetryTimer.Tick += (_, _) => RunPendingStartupRefreshesWhenOnline();
        _playbackLayoutRefreshTimer.Interval = 80;
        _playbackLayoutRefreshTimer.Tick += (_, _) =>
        {
            _playbackLayoutRefreshTimer.Stop();
            EnsurePlaybackControlsVisible();
            if (WindowState == FormWindowState.Maximized)
            {
                BeginInvokeIfReady(EnsurePlaybackControlsVisible);
            }
        };

        ConfigureNativeDarkModeSupport();
        BuildLayout();
        LocationChanged += (_, _) => PositionDownloadProgressDialog();
        Resize += (_, _) =>
        {
            UpdateRestoreWindowImageButtonVisibility();
            UpdateTvGuideButtonVisibility();
        };
        SizeChanged += (_, _) =>
        {
            if (WindowState == FormWindowState.Minimized)
            {
                MinimizeDownloadProgressDialogToArrow();
                return;
            }

            PositionDownloadProgressDialog();
        };
        LoadState();
        ApplyBundledBrandingAssets();
        ApplyLanguage();
        ApplyTheme();
        ApplySimpleModeUi();
    }

    private static void MigrateLegacyStateFile(string legacyStateFilePath, string stateFilePath)
    {
        if (File.Exists(stateFilePath) || !File.Exists(legacyStateFilePath))
        {
            return;
        }

        try
        {
            var stateDirectory = Path.GetDirectoryName(stateFilePath);
            if (!string.IsNullOrWhiteSpace(stateDirectory))
            {
                Directory.CreateDirectory(stateDirectory);
            }

            File.Copy(legacyStateFilePath, stateFilePath);
        }
        catch
        {
            // Keep startup working even if legacy settings cannot be migrated.
        }
    }

    private void ApplyBundledBrandingAssets()
    {
        ApplyDefaultAppIcon();

        var bundledBannerBase64 = TryReadAssetAsBase64(DefaultAppBannerFileName);
        if (!string.IsNullOrWhiteSpace(bundledBannerBase64))
        {
            _appLogoPngBase64 = bundledBannerBase64;
            ApplyAppLogo();
        }

        if (string.IsNullOrWhiteSpace(_startupSplashImagePath) || !File.Exists(_startupSplashImagePath))
        {
            _startupSplashImagePath = null;
            UpdateStartupSplashModeChecks();
        }
    }

    private string? GetStartupSplashImagePath()
    {
        if (IsEnglish && _showStartupSplash)
        {
            var englishSplashPath = FindBundledAssetPath(EnglishStartupSplashFileName);
            if (!string.IsNullOrWhiteSpace(englishSplashPath))
            {
                return englishSplashPath;
            }
        }

        if (!string.IsNullOrWhiteSpace(_startupSplashImagePath) && File.Exists(_startupSplashImagePath))
        {
            return _startupSplashImagePath;
        }

        return FindBundledAssetPath(DefaultStartupSplashFileName);
    }

    private void ConfigureWindowsViewMenu()
    {
        _openWithWindowsButton.CheckOnClick = true;
        _minimizeCloseToTrayButton.CheckOnClick = true;
        _openMinimizedButton.CheckOnClick = true;
        _trayOnlyButton.CheckOnClick = true;

        _openWithWindowsButton.CheckedChanged += (_, _) =>
        {
            if (_isLoadingState)
            {
                return;
            }

            _openWithWindows = _openWithWindowsButton.Checked;
            SyncOpenWithWindowsRegistry();
            SaveState();
        };
        _minimizeCloseToTrayButton.CheckedChanged += (_, _) =>
        {
            if (_isLoadingState)
            {
                return;
            }

            _minimizeCloseToTray = _minimizeCloseToTrayButton.Checked;
            UpdateNotificationIconVisibility();
            SaveState();
        };
        _openMinimizedButton.CheckedChanged += (_, _) =>
        {
            if (_isLoadingState)
            {
                return;
            }

            _openMinimized = _openMinimizedButton.Checked;
            SaveState();
        };
        _trayOnlyButton.CheckedChanged += (_, _) =>
        {
            if (_isLoadingState)
            {
                return;
            }

            _trayOnly = _trayOnlyButton.Checked;
            UpdateNotificationIconVisibility();
            if (_trayOnly)
            {
                HideToNotificationArea();
            }
            else
            {
                ShowInTaskbar = true;
            }
            SaveState();
        };

        _windowsViewMenu.DropDownItems.Add(_openWithWindowsButton);
        _windowsViewMenu.DropDownItems.Add(_minimizeCloseToTrayButton);
        _windowsViewMenu.DropDownItems.Add(_openMinimizedButton);
        _windowsViewMenu.DropDownItems.Add(_trayOnlyButton);

        _exitStreamTrayButton.Click += (_, _) =>
        {
            _allowExitFromTray = true;
            Close();
        };
        _notifyIconMenu.Items.Add(_exitStreamTrayButton);
        _notifyIcon.ContextMenuStrip = _notifyIconMenu;
        _notifyIcon.Text = "Stream";
        _notifyIcon.DoubleClick += (_, _) =>
        {
            RestoreFromNotificationArea();
        };
        UpdateWindowsViewChecks();
        UpdateNotificationIconIcon();
    }

    private void UpdateWindowsViewChecks()
    {
        _openWithWindowsButton.Checked = _openWithWindows;
        _minimizeCloseToTrayButton.Checked = _minimizeCloseToTray;
        _openMinimizedButton.Checked = _openMinimized;
        _trayOnlyButton.Checked = _trayOnly;
    }

    private void ApplyWindowsViewStateOnStartup()
    {
        if (_windowsViewStartupApplied)
        {
            return;
        }

        _windowsViewStartupApplied = true;
        BeginInvokeIfReady(() =>
        {
            UpdateNotificationIconVisibility();
            _windowStateBeforeNotificationArea = FormWindowState.Maximized;

            if (_trayOnly || (_openMinimized && _minimizeCloseToTray))
            {
                HideToNotificationArea();
                return;
            }

            if (_openMinimized)
            {
                WindowState = FormWindowState.Minimized;
            }
        });
    }

    private void HideToNotificationArea()
    {
        if (WindowState != FormWindowState.Minimized)
        {
            _windowStateBeforeNotificationArea = WindowState;
        }

        UpdateNotificationIconVisibility();
        ShowInTaskbar = false;
        Hide();
    }

    private void RestoreFromNotificationArea()
    {
        Show();
        ShowInTaskbar = !_trayOnly;
        if (WindowState == FormWindowState.Minimized)
        {
            WindowState = _windowStateBeforeNotificationArea == FormWindowState.Minimized
                ? FormWindowState.Maximized
                : _windowStateBeforeNotificationArea;
        }
        Activate();
        UpdateNotificationIconVisibility();
    }

    internal void RestoreFromExternalActivation()
    {
        RestoreFromNotificationArea();
    }

    private void UpdateNotificationIconVisibility()
    {
        UpdateNotificationIconIcon();
        _notifyIcon.Visible = _minimizeCloseToTray || _trayOnly;
    }

    private void UpdateNotificationIconIcon()
    {
        _notifyIcon.Icon = _appIcon ?? Icon ?? SystemIcons.Application;
    }

    private void SyncOpenWithWindowsRegistry()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", writable: true)
                ?? Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
            if (key is null)
            {
                return;
            }

            const string valueName = "Stream";
            if (_openWithWindows)
            {
                var exePath = Application.ExecutablePath;
                key.SetValue(valueName, $"\"{exePath}\" --windows-startup");
            }
            else
            {
                key.DeleteValue(valueName, throwOnMissingValue: false);
            }
        }
        catch
        {
            // Keep settings usable even if Windows blocks Run-key updates.
        }
    }

    private static string? TryReadAssetAsBase64(string fileName)
    {
        var path = FindBundledAssetPath(fileName);
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        try
        {
            return Convert.ToBase64String(File.ReadAllBytes(path));
        }
        catch
        {
            return null;
        }
    }

    private static string? FindBundledAssetPath(string fileName)
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, fileName),
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName),
            Path.Combine(Environment.CurrentDirectory, fileName)
        };

        var exactPath = candidates.FirstOrDefault(File.Exists);
        if (!string.IsNullOrWhiteSpace(exactPath))
        {
            return exactPath;
        }

        foreach (var candidate in candidates)
        {
            var directory = Path.GetDirectoryName(candidate);
            if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            {
                continue;
            }

            var matchingFile = Directory.EnumerateFiles(directory)
                .FirstOrDefault(path => string.Equals(Path.GetFileName(path), fileName, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrWhiteSpace(matchingFile))
            {
                return matchingFile;
            }
        }

        return null;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyMaximizedWorkingArea();
        ApplyTitleBarTheme();
        ApplyNativeScrollBarTheme(this);
        ApplyThemeRecursive(this, _darkMode ? DarkSurface : SystemColors.Control, _darkMode ? DarkText : SystemColors.ControlText);
    }

    private void ApplyMaximizedWorkingArea()
    {
        var screen = IsHandleCreated ? Screen.FromHandle(Handle) : Screen.PrimaryScreen;
        if (screen is not null)
        {
            MaximizedBounds = screen.WorkingArea;
        }
    }

    private void BuildLayout()
    {
        BuildMenu();

        _layout.Dock = DockStyle.Fill;
        _layout.Panel1MinSize = 0;
        _layout.Panel2MinSize = 0;
        _layout.FixedPanel = FixedPanel.Panel1;
        _layout.SplitterMoved += (_, _) =>
        {
            EnsureVideoPanelFullyVisible();
            PositionHeaderImageButtons();
        };
        _layout.SizeChanged += (_, _) =>
        {
            EnsureVideoPanelFullyVisible();
            PositionHeaderImageButtons();
        };

        BuildTabs();
        BuildVideoPanel();

        _layout.Panel1.Controls.Add(_tabHost);
        _layout.Panel2.Controls.Add(_videoHost);

        _rootLayout.Dock = DockStyle.Fill;
        _rootLayout.Padding = Padding.Empty;
        _rootLayout.RowCount = 3;
        _rootLayout.ColumnCount = 1;
        _rootLayout.RowStyles.Clear();
        _rootLayout.ColumnStyles.Clear();
        _rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        _rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        _rootLayout.Controls.Clear();
        _searchBar = BuildSearchBar();
        _rootLayout.Controls.Add(_searchBar, 0, 0);
        _rootLayout.Controls.Add(_layout, 0, 1);
        _rootLayout.Controls.Add(BuildFooter(), 0, 2);
        ApplyFooterResponsiveVisibility();

        Controls.Add(_rootLayout);
        InitializeInAppExpiryPopup();
        InitializeInAppDialogHost();
    }

    private void UpdateRestoreWindowImageButtonVisibility()
    {
        var showRestore = WindowState == FormWindowState.Maximized;
        _restoreWindowImageButton.Visible = showRestore;
        _restoreWindowButton.Visible = false;
        if (showRestore)
        {
            _restoreWindowImageButton.BringToFront();
        }
    }

    private Control BuildFooter()
    {
        _footerPanel.Dock = DockStyle.Fill;
        _footerPanel.Padding = new Padding(6, 0, 10, 2);
        _footerPanel.Controls.Clear();
        _developerLabel.Dock = DockStyle.Fill;
        _developerLabel.TextAlign = ContentAlignment.MiddleLeft;
        _developerLabel.Font = new Font(Font.FontFamily, Font.Size * 0.9f, FontStyle.Regular);
        ApplyDeveloperCreditTextColor();
        _developerLabel.Text = "Udviklet af Lars Gade";
        _footerPanel.Controls.Add(_developerLabel);
        return _footerPanel;
    }

    private Control BuildSearchBar()
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, Padding = new Padding(0, 6, 6, 4) };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, SearchMenuColumnWidth));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, SearchLabelColumnWidth));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, GetSearchBoxColumnWidth(panel.Padding)));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, SearchClearButtonColumnWidth));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _headerMenuButton.AutoSize = false;
        _headerMenuButton.Dock = DockStyle.None;
        _headerMenuButton.Anchor = AnchorStyles.Left | AnchorStyles.Top;
        _headerMenuButton.Height = HeaderMenuIconButtonSize;
        _headerMenuButton.Width = HeaderMenuIconButtonSize;
        _headerMenuButton.Margin = new Padding(GetHeaderMenuButtonLeftMargin(HeaderMenuIconButtonSize), GetHeaderMenuButtonTopMargin(), 0, 2);
        _headerMenuButton.TabStop = false;
        _headerMenuButton.Cursor = Cursors.Hand;
        _headerMenuButton.FlatStyle = FlatStyle.Flat;
        _headerMenuButton.FlatAppearance.BorderSize = 0;
        _headerMenuButton.FlatAppearance.BorderColor = _darkMode ? DarkSurface : Color.Black;
        _headerMenuButton.UseVisualStyleBackColor = false;
        _headerMenuButton.BackColor = _darkMode ? DarkSurface : Color.Black;
        _headerMenuButton.FlatAppearance.MouseOverBackColor = _headerMenuButton.BackColor;
        _headerMenuButton.FlatAppearance.MouseDownBackColor = _headerMenuButton.BackColor;
        ApplyHeaderMenuButtonImage();
        _headerMenuButton.Click += (_, _) =>
        {
            if (WindowState != FormWindowState.Maximized)
            {
                MaximizeFromHeaderButton();
                return;
            }

            _settingsMenu.DropDown.Show(_headerMenuButton, new Point(0, _headerMenuButton.Height));
        };
        panel.Controls.Add(_headerMenuButton, 0, 0);

        _searchLabel.Image = null;
        _searchLabel.Text = string.Empty;
        _searchLabel.Visible = false;
        _searchLabel.ImageAlign = ContentAlignment.MiddleCenter;
        _searchLabel.AutoSize = false;
        _searchLabel.Dock = DockStyle.None;
        _searchLabel.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
        _searchLabel.Height = SearchIconSize;
        _searchLabel.Width = SearchIconSize;
        _searchLabel.Margin = new Padding(4, SearchControlsTopMargin, 2, 2);
        _searchLabel.TextAlign = ContentAlignment.MiddleCenter;
        _searchLabel.ForeColor = Color.White;
        _searchLabel.BackColor = _darkMode ? DarkSurface : Color.Black;
        panel.Controls.Add(_searchLabel, 1, 0);
        _searchLabel.BringToFront();
        _frontSearchBoxHost.AutoSize = false;
        _frontSearchBoxHost.Dock = DockStyle.None;
        _frontSearchBoxHost.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
        _frontSearchBoxHost.Height = SearchBoxHeight;
        _frontSearchBoxHost.MinimumSize = new Size(0, SearchBoxHeight);
        _frontSearchBoxHost.MaximumSize = new Size(0, SearchBoxHeight);
        _frontSearchBoxHost.Margin = new Padding(SearchBoxLeftInset, SearchControlsTopMargin, 0, 2);
        _frontSearchBoxHost.Padding = new Padding(4, 0, 0, 0);
        _frontSearchBoxHost.BorderStyle = BorderStyle.None;
        _frontSearchBoxHost.BackColor = GetSearchInputBackColor();
        _frontSearchBoxHost.Cursor = Cursors.IBeam;
        _frontSearchBoxHost.Resize += (_, _) =>
        {
            UpdateFrontSearchBoxVerticalPadding();
            _frontSearchBoxHost.Invalidate();
        };
        _frontSearchBoxHost.Paint += (_, e) =>
        {
            if (_simpleMode)
            {
                return;
            }

            using var pen = new Pen(GetListFrameBorderColor());
            var bounds = new Rectangle(0, 0, Math.Max(0, _frontSearchBoxHost.ClientSize.Width - 1), Math.Max(0, _frontSearchBoxHost.ClientSize.Height - 1));
            e.Graphics.DrawRectangle(pen, bounds);
        };
        _frontSearchBoxHost.Click += (_, _) =>
        {
            _frontSearchPlaceholderHiddenByClick = true;
            UpdateClearSearchIconVisibility();
            _frontSearchBox.Focus();
        };

        _clearSearchIcon.AutoSize = false;
        _clearSearchIcon.Dock = DockStyle.None;
        _clearSearchIcon.Width = 24;
        _clearSearchIcon.Height = Math.Max(0, SearchBoxHeight - 2);
        _clearSearchIcon.Margin = Padding.Empty;
        _clearSearchIcon.Text = "X";
        _clearSearchIcon.TextAlign = ContentAlignment.MiddleCenter;
        _clearSearchIcon.Cursor = Cursors.Hand;
        _clearSearchIcon.BackColor = _frontSearchBoxHost.BackColor;
        _clearSearchIcon.ForeColor = _darkMode ? DarkText : SystemColors.ControlText;
        _clearSearchIcon.AccessibleName = L("Ryd søgning", "Clear search");
        _clearSearchIcon.Click += (_, _) => ClearSearchAndApplyFilter();

        _frontSearchBox.AutoSize = false;
        _frontSearchBox.Dock = DockStyle.None;
        _frontSearchBox.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
        _frontSearchBox.BorderStyle = BorderStyle.None;
        _frontSearchBox.Font = new Font(_frontSearchBox.Font.FontFamily, _frontSearchBox.Font.Size * SearchTextFontScale, _frontSearchBox.Font.Style);
        _frontSearchBox.Height = Math.Min(SearchBoxHeight - 2, _frontSearchBox.PreferredHeight);
        _frontSearchBox.MinimumSize = new Size(0, _frontSearchBox.Height);
        _frontSearchBox.Margin = Padding.Empty;
        _frontSearchBox.BackColor = _frontSearchBoxHost.BackColor;
        _frontSearchBox.ForeColor = _darkMode ? DarkText : SystemColors.ControlText;
        _frontSearchBox.PlaceholderText = string.Empty;
        _frontSearchBox.Cursor = Cursors.IBeam;
        _frontSearchBox.MouseDown += (_, _) =>
        {
            _frontSearchPlaceholderHiddenByClick = true;
            UpdateClearSearchIconVisibility();
            _frontSearchBox.Focus();
        };

        _frontSearchPlaceholderLabel.AutoSize = false;
        _frontSearchPlaceholderLabel.Font = new Font(_frontSearchBox.Font.FontFamily, _frontSearchBox.Font.Size, _frontSearchBox.Font.Style);
        _frontSearchPlaceholderLabel.BackColor = _frontSearchBoxHost.BackColor;
        _frontSearchPlaceholderLabel.ForeColor = _placeholderAndCreditText;
        _frontSearchPlaceholderLabel.Text = GetSearchPlaceholderText();
        _frontSearchPlaceholderLabel.TextAlign = ContentAlignment.MiddleLeft;
        _frontSearchPlaceholderLabel.Padding = new Padding(0);
        _frontSearchPlaceholderLabel.Cursor = Cursors.IBeam;
        _frontSearchPlaceholderLabel.Click += (_, _) =>
        {
            _frontSearchPlaceholderHiddenByClick = true;
            UpdateClearSearchIconVisibility();
            _frontSearchBox.Focus();
        };
        _frontSearchPlaceholderLabel.MouseDown += (_, _) =>
        {
            _frontSearchPlaceholderHiddenByClick = true;
            UpdateClearSearchIconVisibility();
            _frontSearchBox.Focus();
        };
        _searchDebounceTimer.Interval = 180;
        _searchDebounceTimer.Tick += (_, _) =>
        {
            _searchDebounceTimer.Stop();
            ApplySearchFilter();
        };
        _frontSearchBox.TextChanged += (_, _) =>
        {
            _searchDebounceTimer.Stop();
            _searchDebounceTimer.Start();
            if (!string.IsNullOrEmpty(_frontSearchBox.Text))
            {
                _frontSearchPlaceholderHiddenByClick = false;
            }
            UpdateClearSearchIconVisibility();
        };
        _frontSearchBox.GotFocus += (_, _) =>
        {
            _frontSearchPlaceholderHiddenByClick = true;
            UpdateClearSearchIconVisibility();
        };
        _frontSearchBox.LostFocus += (_, _) =>
        {
            _frontSearchPlaceholderHiddenByClick = false;
            UpdateClearSearchIconVisibility();
        };
        _frontSearchBoxHost.Controls.Add(_frontSearchBox);
        _frontSearchBoxHost.Controls.Add(_frontSearchPlaceholderLabel);
        _frontSearchBoxHost.Controls.Add(_clearSearchIcon);
        _clearSearchIcon.BringToFront();
        UpdateFrontSearchBoxVerticalPadding();
        panel.Controls.Add(_frontSearchBoxHost, 2, 0);
        UpdateClearSearchIconVisibility();

        _clearSearchButton.Visible = false;

        ConfigureActiveRecordingsStatusPanel();

        _appLogoHost.Dock = DockStyle.Fill;
        _appLogoHost.Margin = Padding.Empty;
        _appLogoHost.Padding = Padding.Empty;
        _appLogoHost.Resize += (_, _) =>
        {
            PositionAppLogo();
            PositionHeaderImageButtons();
        };
        _appLogoHost.VisibleChanged += (_, _) => PositionAppLogo();
        _appLogoHost.HandleCreated += (_, _) => PositionAppLogo();

        _expiryWarningImageBox.SizeMode = PictureBoxSizeMode.Zoom;
        _expiryWarningImageBox.Size = AppLogoDisplaySize;
        _expiryWarningImageBox.Margin = Padding.Empty;
        _expiryWarningImageBox.BackColor = Color.Transparent;
        _expiryWarningImageBox.Visible = false;
        _appLogoHost.Controls.Add(_expiryWarningImageBox);
        _expiryWarningImageTimer.Tick += (_, _) => HideExpiryWarningImage();

        _appLogoBox.SizeMode = PictureBoxSizeMode.Zoom;
        _appLogoBox.Size = AppLogoDisplaySize;
        _appLogoBox.Margin = Padding.Empty;
        _appLogoBox.BackColor = Color.Transparent;
        _appLogoBox.Visible = false;
        _appLogoHost.Controls.Add(_appLogoBox);

        _clockPanel = new FlickerFreeTableLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = AppLogoClockReservedWidth,
            RowCount = 2,
            ColumnCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _clockPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        _clockPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));

        _clockLabel.Dock = DockStyle.Fill;
        _clockLabel.TextAlign = ContentAlignment.TopCenter;
        _clockLabel.Font = new Font(Font.FontFamily, Font.Size * 1.98f, FontStyle.Bold);

        _dateLabel.Dock = DockStyle.Fill;
        _dateLabel.TextAlign = ContentAlignment.TopCenter;
        _dateLabel.Font = new Font(_clockLabel.Font.FontFamily, _clockLabel.Font.Size * 0.5f, FontStyle.Regular);

        UpdateClockAndDateLabels();
        _clockPanel.Controls.Add(_clockLabel, 0, 0);
        _clockPanel.Controls.Add(_dateLabel, 0, 1);
        _appLogoHost.Controls.Add(_clockPanel);
        ConfigureDownloadMinimizedButton();
        _restoreWindowImageButton.SizeMode = PictureBoxSizeMode.CenterImage;
        _restoreWindowImageButton.Cursor = Cursors.Hand;
        _restoreWindowImageButton.Size = new Size(28, 28);
        _restoreWindowImageButton.Dock = DockStyle.None;
        _restoreWindowImageButton.Anchor = AnchorStyles.Left | AnchorStyles.Top;
        _restoreWindowImageButton.Margin = Padding.Empty;
        _restoreWindowImageButton.Location = new Point(12, 16);
        _restoreWindowImageButton.Image = GetButtonImage(RestoreWindowImageFileName);
        _restoreWindowImageButton.Visible = WindowState == FormWindowState.Maximized;
        _restoreWindowImageButton.Click += (_, _) => WindowState = FormWindowState.Normal;
        _restoreWindowButton.Text = "Minimer";
        _restoreWindowButton.AccessibleName = "Minimer";
        _restoreWindowButton.AutoSize = false;
        _restoreWindowButton.Size = new Size(96, 32);
        _restoreWindowButton.Dock = DockStyle.None;
        _restoreWindowButton.Anchor = AnchorStyles.Left | AnchorStyles.Top;
        _restoreWindowButton.Margin = Padding.Empty;
        _restoreWindowButton.Location = new Point(12, 14);
        _restoreWindowButton.Visible = false;
        _restoreWindowButton.Click += (_, _) => WindowState = _simpleMode ? FormWindowState.Normal : FormWindowState.Minimized;
        _appLogoHost.Controls.Add(_restoreWindowImageButton);
        _appLogoHost.Controls.Add(_restoreWindowButton);
        _appLogoHost.Controls.Add(_downloadMinimizedButton);
        _appLogoHost.Controls.Add(_activeRecordingsStatusPanel);
        _restoreWindowImageButton.BringToFront();
        _restoreWindowButton.BringToFront();
        _downloadMinimizedButton.BringToFront();
        _activeRecordingsStatusPanel.BringToFront();
        panel.Controls.Add(_appLogoHost, 4, 0);
        PositionAppLogo();
        PositionHeaderImageButtons();
        return panel;
    }

    private static int GetHeaderMenuButtonLeftMargin(int buttonWidth)
    {
        return Math.Max(0, ((SidebarNavWidth - buttonWidth) / 2) - HeaderMenuSidebarAlignmentNudgeLeft);
    }

    private static int GetHeaderMenuButtonTopMargin()
    {
        return SearchControlsTopMargin + Math.Max(0, (SearchBoxHeight - HeaderMenuIconButtonSize) / 2);
    }





    private void RegisterAppContextMenus()
    {
        RegisterContextMenuTheme(_channelContextMenu);
        RegisterContextMenuTheme(_downloadContextMenu);
        RegisterContextMenuTheme(_seriesContextMenu);
        RegisterContextMenuTheme(_localVideosContextMenu);
        RegisterContextMenuTheme(_recordButtonContextMenu);
        RegisterContextMenuTheme(_favoritesContextMenu);
        RegisterContextMenuTheme(_favoriteTimelineContextMenu);
        RegisterContextMenuTheme(_favoriteChannelListContextMenu);
        RegisterContextMenuTheme(_notifyIconMenu);
    }

    public bool PreFilterMessage(ref Message m)
    {
        if (m.Msg is WmLButtonDown or WmRButtonDown or WmMButtonDown)
        {
            RestoreSearchPlaceholderIfClickOutsideSearch(m.HWnd);
        }

        return false;
    }

    private void RestoreSearchPlaceholderIfClickOutsideSearch(IntPtr messageWindowHandle)
    {
        if (!_frontSearchBoxHost.IsHandleCreated || !string.IsNullOrEmpty(_frontSearchBox.Text))
        {
            return;
        }

        var clickedControl = Control.FromHandle(messageWindowHandle);
        if (clickedControl is not null && (ReferenceEquals(clickedControl, _frontSearchBoxHost) || _frontSearchBoxHost.Contains(clickedControl)))
        {
            return;
        }

        if (_frontSearchBox.Focused)
        {
            _ = SetFocus(IntPtr.Zero);
        }

        _frontSearchPlaceholderHiddenByClick = false;
        UpdateClearSearchIconVisibility();
    }

    private void UpdateFrontSearchBoxVerticalPadding()
    {
        if (_frontSearchBoxHost.ClientSize.Height <= 0)
        {
            return;
        }

        var desiredPadding = new Padding(4, 0, 0, 0);
        if (_frontSearchBoxHost.Padding != desiredPadding)
        {
            _frontSearchBoxHost.Padding = desiredPadding;
        }

        var innerTop = 1;
        var innerHeight = Math.Max(0, _frontSearchBoxHost.ClientSize.Height - 2);
        var clearIconWidth = _clearSearchIcon.Width;
        var clearIconBounds = new Rectangle(
            Math.Max(_frontSearchBoxHost.Padding.Left, _frontSearchBoxHost.ClientSize.Width - clearIconWidth - 1),
            innerTop,
            clearIconWidth,
            innerHeight);
        if (_clearSearchIcon.Bounds != clearIconBounds)
        {
            _clearSearchIcon.Bounds = clearIconBounds;
        }

        var textBoxHeight = Math.Max(_frontSearchBox.MinimumSize.Height, Math.Min(_frontSearchBox.PreferredHeight, innerHeight));
        var textBoxTop = Math.Max(innerTop, innerTop + ((innerHeight - textBoxHeight) / 2));
        var textBoxLeft = _frontSearchBoxHost.Padding.Left;
        var textBoxWidth = Math.Max(0, clearIconBounds.Left - textBoxLeft - 2);
        var desiredBounds = new Rectangle(textBoxLeft, textBoxTop, textBoxWidth, textBoxHeight);
        if (_frontSearchBox.Bounds != desiredBounds)
        {
            _frontSearchBox.Bounds = desiredBounds;
        }

        var placeholderBounds = new Rectangle(textBoxLeft, innerTop, textBoxWidth, innerHeight);
        if (_frontSearchPlaceholderLabel.Bounds != placeholderBounds)
        {
            _frontSearchPlaceholderLabel.Bounds = placeholderBounds;
        }
    }

    private void UpdateClockAndDateLabels()
    {
        var now = ConvertUtcToConfiguredTime(DateTime.UtcNow);
        var clockText = IsEnglish
            ? now.ToString("h':'mm tt", CultureInfo.InvariantCulture).ToLowerInvariant()
            : now.ToString("HH':'mm", CultureInfo.GetCultureInfo("da-DK"));
        var dateText = IsEnglish
            ? FormatEnglishDate(now)
            : now.ToString("d'.' MMM yyyy", CultureInfo.GetCultureInfo("da-DK"));

        if (!string.Equals(_clockLabel.Text, clockText, StringComparison.Ordinal))
        {
            _clockLabel.Text = clockText;
        }

        if (!string.Equals(_dateLabel.Text, dateText, StringComparison.Ordinal))
        {
            _dateLabel.Text = dateText;
        }
    }

    private static string FormatEnglishDate(DateTime date)
    {
        var suffix = date.Day % 100 is >= 11 and <= 13
            ? "th"
            : (date.Day % 10) switch
            {
                1 => "st",
                2 => "nd",
                3 => "rd",
                _ => "th"
            };

        return $"{date.ToString("MMM", CultureInfo.InvariantCulture)}. {date.Day}{suffix} {date.Year}";
    }

    private void PositionHeaderImageButtons()
    {
        var targetLeft = 12;
        if (_appLogoHost.IsHandleCreated && _videoSurfacePanel.IsHandleCreated)
        {
            var videoLeftInHeader = _videoSurfacePanel.PointToScreen(Point.Empty);
            targetLeft = Math.Max(0, _appLogoHost.PointToClient(videoLeftInHeader).X);
        }
        else if (_appLogoHost.IsHandleCreated && _layout.Panel2.IsHandleCreated)
        {
            var videoLeftInHeader = _layout.Panel2.PointToScreen(Point.Empty);
            targetLeft = Math.Max(0, _appLogoHost.PointToClient(videoLeftInHeader).X);
        }
        else if (_searchBar is not null && _appLogoHost.IsHandleCreated && _searchBar.IsHandleCreated)
        {
            var videoLeftInHeader = _searchBar.PointToScreen(new Point(GetFixedListPanelWidth(), 0));
            targetLeft = Math.Max(0, _appLogoHost.PointToClient(videoLeftInHeader).X);
        }

        _restoreWindowImageButton.Location = new Point(targetLeft + RestoreWindowIconLeftAlignmentOffset, 16);
        _restoreWindowButton.Location = new Point(targetLeft + RestoreWindowIconLeftAlignmentOffset, _simpleMode ? 16 : 14);
    }

    private void PositionAppLogo()
    {
        if (_appLogoHost.ClientSize.Width <= 0 || _appLogoHost.ClientSize.Height <= 0)
        {
            return;
        }

        var clockReservedWidth = AppLogoClockReservedWidth;
        var logoRightLimit = Math.Max(0, _appLogoHost.ClientSize.Width - clockReservedWidth);

        var playbackHeaderBounds = GetPlaybackHeaderBounds();
        var logoWidthLimit = playbackHeaderBounds.Width > 0 ? playbackHeaderBounds.Width : logoRightLimit;
        var logoWidth = Math.Min(AppLogoDisplaySize.Width, Math.Max(0, logoWidthLimit));
        var logoHeight = Math.Min(AppLogoDisplaySize.Height, Math.Max(0, _appLogoHost.ClientSize.Height));
        if (logoWidth <= 0 || logoHeight <= 0)
        {
            _appLogoBox.Visible = false;
            PositionExpiryWarningImage(clockReservedWidth);
            PositionDownloadMinimizedButton();
            PositionDownloadProgressDialog();
            return;
        }

        _appLogoBox.Size = new Size(logoWidth, logoHeight);
        var centeredLogoLeft = playbackHeaderBounds.Width > 0
            ? playbackHeaderBounds.Left + Math.Max(0, (playbackHeaderBounds.Width - logoWidth) / 2)
            : Math.Max(0, (logoRightLimit - logoWidth) / 2);
        var maxLogoLeft = Math.Max(0, _appLogoHost.ClientSize.Width - logoWidth);
        var clockSafeMaxLogoLeft = Math.Max(0, logoRightLimit - logoWidth);
        var logoLeft = Math.Max(0, Math.Min(centeredLogoLeft, maxLogoLeft));
        if (logoLeft > clockSafeMaxLogoLeft && logoLeft + logoWidth > logoRightLimit)
        {
            logoLeft = clockSafeMaxLogoLeft;
        }
        _appLogoBox.Location = new Point(logoLeft, 0);
        _appLogoBox.Visible = _showAppBanner && _appLogoBox.Image is not null;
        PositionExpiryWarningImage(clockReservedWidth);
        PositionDownloadMinimizedButton();
        PositionDownloadProgressDialog();
    }

    private Rectangle GetPlaybackHeaderBounds()
    {
        if (_appLogoHost.IsHandleCreated && _layout.Panel2.IsHandleCreated)
        {
            var playbackLeft = _appLogoHost.PointToClient(_layout.Panel2.PointToScreen(Point.Empty)).X;
            var playbackRight = _appLogoHost.PointToClient(_layout.Panel2.PointToScreen(new Point(_layout.Panel2.Width, 0))).X;
            var left = Math.Max(0, playbackLeft);
            var right = Math.Min(_appLogoHost.ClientSize.Width, Math.Max(left, playbackRight));
            return new Rectangle(left, 0, Math.Max(0, right - left), _appLogoHost.ClientSize.Height);
        }

        if (_searchBar is not null && _appLogoHost.IsHandleCreated && _searchBar.IsHandleCreated)
        {
            var left = Math.Max(0, _appLogoHost.PointToClient(_searchBar.PointToScreen(new Point(GetFixedListPanelWidth(), 0))).X);
            var right = Math.Max(left, _appLogoHost.ClientSize.Width);
            return new Rectangle(left, 0, Math.Max(0, right - left), _appLogoHost.ClientSize.Height);
        }

        return new Rectangle(0, 0, _appLogoHost.ClientSize.Width, _appLogoHost.ClientSize.Height);
    }


    private void PositionExpiryWarningImage(int clockReservedWidth)
    {
        if (!_expiryWarningImageBox.Visible)
        {
            return;
        }

        var clockLeft = Math.Max(0, _appLogoHost.ClientSize.Width - clockReservedWidth);
        var restoreRight = _restoreWindowImageButton.Visible
            ? _restoreWindowImageButton.Right
            : 0;
        var notificationLeft = Math.Max(0, restoreRight + ExpiryWarningClockGap);
        var availableWidth = Math.Max(0, clockLeft - notificationLeft);
        var imageWidth = Math.Min(AppLogoDisplaySize.Width, availableWidth);
        var imageHeight = Math.Min(AppLogoDisplaySize.Height, Math.Max(0, _appLogoHost.ClientSize.Height));
        if (imageWidth <= 0 || imageHeight <= 0)
        {
            return;
        }

        _expiryWarningImageBox.Size = new Size(imageWidth, imageHeight);
        _expiryWarningImageBox.Location = new Point(notificationLeft, 0);
    }

    private void ConfigureDownloadMinimizedButton()
    {
        _downloadMinimizedButton.Text = string.Empty;
        _downloadMinimizedButton.AccessibleName = "Downloads";
        _downloadMinimizedButton.Width = 42;
        _downloadMinimizedButton.Height = 42;
        _downloadMinimizedButton.Visible = _downloadListEntries.Count > 0;
        _downloadMinimizedButton.Cursor = Cursors.Hand;
        _downloadMinimizedButton.FlatStyle = FlatStyle.Flat;
        _downloadMinimizedButton.FlatAppearance.BorderSize = 0;
        _downloadMinimizedButton.FlatAppearance.MouseDownBackColor = Color.Transparent;
        _downloadMinimizedButton.FlatAppearance.MouseOverBackColor = Color.Transparent;
        _downloadMinimizedButton.UseVisualStyleBackColor = false;
        _downloadMinimizedButton.BackColor = Color.Transparent;
        _downloadMinimizedButton.ForeColor = Color.Transparent;
        _downloadMinimizedButton.Image = GetButtonImage(DownloadButtonImageFileName, 1.5f);
        _downloadMinimizedButton.ImageAlign = ContentAlignment.MiddleCenter;
        _downloadMinimizedButton.TextImageRelation = TextImageRelation.Overlay;
        _downloadMinimizedButton.TabStop = false;
        _downloadMinimizedButton.NotifyDefault(false);
        _downloadMinimizedButton.Click += (_, _) => RestoreDownloadProgressDialogFromArrow();
        PositionDownloadMinimizedButton();
    }

    private void PositionDownloadMinimizedButton()
    {
        if (_appLogoHost.ClientSize.Width <= 0)
        {
            return;
        }

        _downloadMinimizedButton.Location = new Point(
            Math.Max(0, _appLogoHost.ClientSize.Width - AppLogoClockReservedWidth - _downloadMinimizedButton.Width - 8),
            9);
    }



    private void ConfigureActiveRecordingsStatusPanel()
    {
        _activeRecordingsStatusPanel.AutoSize = true;
        _activeRecordingsStatusPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _activeRecordingsStatusPanel.Dock = DockStyle.None;
        _activeRecordingsStatusPanel.Anchor = AnchorStyles.Left | AnchorStyles.Top;
        _activeRecordingsStatusPanel.Margin = new Padding(12, 16, 0, 2);
        _activeRecordingsStatusPanel.Location = new Point(12, 16);
        _activeRecordingsStatusPanel.Padding = Padding.Empty;
        _activeRecordingsStatusPanel.WrapContents = false;
        _activeRecordingsStatusPanel.BackColor = Color.Transparent;
        _activeRecordingsStatusPanel.Cursor = Cursors.Hand;
        _activeRecordingsStatusPanel.Click += (_, _) => ShowActiveRecordingsDialog();

        _activeRecordingsStatusDot.AutoSize = true;
        _activeRecordingsStatusDot.Text = "●";
        _activeRecordingsStatusDot.Font = new Font(Font.FontFamily, Font.Size * 2f, FontStyle.Bold);
        _activeRecordingsStatusDot.ForeColor = Color.Red;
        _activeRecordingsStatusDot.BackColor = Color.Transparent;
        _activeRecordingsStatusDot.Margin = new Padding(0, 0, 4, 0);
        _activeRecordingsStatusDot.Click += (_, _) => ShowActiveRecordingsDialog();

        _activeRecordingsStatusLink.AutoSize = true;
        _activeRecordingsStatusLink.Text = "Optagelse i gang";
        _activeRecordingsStatusLink.LinkColor = Color.White;
        _activeRecordingsStatusLink.ActiveLinkColor = Color.White;
        _activeRecordingsStatusLink.VisitedLinkColor = Color.White;
        _activeRecordingsStatusLink.DisabledLinkColor = Color.White;
        _activeRecordingsStatusLink.LinkBehavior = LinkBehavior.NeverUnderline;
        _activeRecordingsStatusLink.BackColor = Color.Transparent;
        _activeRecordingsStatusLink.Margin = new Padding(0, 14, 0, 0);
        _activeRecordingsStatusLink.LinkClicked += (_, _) => ShowActiveRecordingsDialog();

        _activeRecordingsStatusPanel.Controls.Add(_activeRecordingsStatusDot);
        _activeRecordingsStatusPanel.Controls.Add(_activeRecordingsStatusLink);
        UpdateActiveRecordingsIndicator();
    }

    private void ClearSearchAndApplyFilter()
    {
        _searchDebounceTimer.Stop();
        if (!string.IsNullOrEmpty(_frontSearchBox.Text))
        {
            _frontSearchBox.Text = string.Empty;
        }

        UpdateClearSearchIconVisibility();
        ApplySearchFilter();
    }

    private void ShowSearchPlaceholderOnStartup()
    {
        if (!string.IsNullOrEmpty(_frontSearchBox.Text))
        {
            return;
        }

        _frontSearchPlaceholderHiddenByClick = false;
        UpdateClearSearchIconVisibility();
        _frontSearchPlaceholderLabel.BringToFront();
        _clearSearchIcon.BringToFront();
    }

    private void UpdateSearchPlaceholderText()
    {
        _frontSearchPlaceholderLabel.Text = GetSearchPlaceholderText();
    }

    private string GetSearchPlaceholderText() => L("Søg", "Search");

    private void UpdateClearSearchIconVisibility()
    {
        var hasSearchText = !string.IsNullOrEmpty(_frontSearchBox.Text);
        _clearSearchIcon.Visible = _frontSearchBoxHost.Visible
            && _frontSearchBox.Visible
            && hasSearchText;
        _frontSearchPlaceholderLabel.Visible = _frontSearchBox.Visible
            && !hasSearchText
            && !_frontSearchBox.Focused
            && !_frontSearchPlaceholderHiddenByClick;
        _frontSearchPlaceholderLabel.BackColor = _frontSearchBoxHost.BackColor;
        if (_frontSearchPlaceholderLabel.Visible)
        {
            _frontSearchPlaceholderLabel.BringToFront();
            _clearSearchIcon.BringToFront();
        }
        _clearSearchIcon.BackColor = _frontSearchBoxHost.BackColor;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);

        Task startupSplashTask = Task.CompletedTask;
        var showMainWindowAfterSplash = false;
        if (!_startupFlowCompleted)
        {
            _startupFlowCompleted = true;
            if (_showStartupSplash && !_startedWithWindows && !_simpleMode)
            {
                Hide();
                showMainWindowAfterSplash = true;
                startupSplashTask = ShowStartupSplashAsync();
            }
        }

        ConfigureSplitterSafe();
        PositionHeaderImageButtons();
        ApplyStartupTabSelection();
        ApplySidebarHiddenState();
        if (_searchBar is not null)
        {
            _searchBar.Visible = true;
        }
        ApplySearchBarResponsiveVisibility();
        ApplySimpleModeUi();

        ApplySearchFilter();
        _ = RefreshFavoritesGridAsync();
        if (HasPlaylistProfiles())
        {
            _statusLabel.Text = "Klar.";
            _ = CheckAndShowExpiryWarningsAsync();
            QueueStartupRefreshesUntilNetworkAvailable();
        }

        if (_lastPlayedItemFromState is not null)
        {
            _lastPlayableItem = _lastPlayedItemFromState;
            if (_playOnStartup && !_simpleMode)
            {
                await PlayItemAsync(_lastPlayedItemFromState);
            }
            else
            {
                ShowStartupScreenImage();
                UpdatePlayPauseButtonText();
            }
            _lastPlayedItemFromState = null;
        }
        else
        {
            ShowStartupScreenImage();
        }

        ApplyWindowsViewStateOnStartup();
        ShowSearchPlaceholderOnStartup();

        await startupSplashTask;
        if (IsDisposed)
        {
            return;
        }

        if (showMainWindowAfterSplash && !_trayOnly)
        {
            Show();
            Activate();
        }
        else if (_trayOnly)
        {
            HideToNotificationArea();
        }

        if (!_trayOnly && !IsDisposed)
        {
            BeginInvokeIfReady(() => Opacity = 1);
        }
    }

    private async Task ShowStartupSplashAsync()
    {
        var splashSize = WindowState == FormWindowState.Maximized ? RestoreBounds.Size : Size;
        if (splashSize.Width < 320 || splashSize.Height < 240)
        {
            splashSize = new Size(1440, 900);
        }

        using var splash = new Form
        {
            FormBorderStyle = FormBorderStyle.None,
            StartPosition = FormStartPosition.CenterScreen,
            Size = splashSize,
            BackColor = Color.Black,
            ShowInTaskbar = false,
            TopMost = true
        };

        var splashImagePath = GetStartupSplashImagePath();
        if (!string.IsNullOrWhiteSpace(splashImagePath) && File.Exists(splashImagePath))
        {
            splash.BackgroundImage = Image.FromFile(splashImagePath);
            splash.BackgroundImageLayout = ImageLayout.Stretch;
        }
        else
        {
            var title = new Label
            {
                Dock = DockStyle.Fill,
                Text = "Stream",
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font(Font.FontFamily, 42, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent
            };
            var subtitle = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 100,
                Text = "Udviklet af Lars Gade",
                TextAlign = ContentAlignment.TopCenter,
                Font = new Font(Font.FontFamily, 24, FontStyle.Regular),
                ForeColor = GetFavoritePlayButtonBackColor(),
                BackColor = Color.Transparent
            };

            splash.Controls.Add(title);
            splash.Controls.Add(subtitle);
        }
        splash.Show();
        await Task.Delay(TimeSpan.FromSeconds(4));
        splash.Close();
    }

    private void SetStartupTab(string tabName)
    {
        _startupTab = tabName;
        UpdateStartupTabChecks();
        SaveState();
    }

    private void UpdateStartupTabChecks()
    {
        _startupChannels.Checked = _startupTab == "Kanaler";
        _startupMovies.Checked = _startupTab == "Film";
        _startupSeries.Checked = _startupTab == "Serier";
        _startupLocalVideos.Checked = _startupTab == "Lokale videoer";
        _startupLocalVideos.Enabled = _localVideosEnabled;
        _startupLocalVideos.Visible = _localVideosEnabled;
        _startupFavorites.Checked = _startupTab == "Favoritter";
        _startupFavoritesChannels.Checked = _startupFavoritesSubTab == "Kanaler";
        _startupFavoritesMovies.Checked = _startupFavoritesSubTab == "Film";
        _startupFavoritesSeries.Checked = _startupFavoritesSubTab == "Serier";
    }

    private void SetStartupFavoritesSubTab(string tabName)
    {
        _startupFavoritesSubTab = tabName;
        UpdateStartupTabChecks();
        SaveState();
    }

    private void SetStartupFavoriteTabAndSubTab(string tabName)
    {
        _startupTab = "Favoritter";
        _startupFavoritesSubTab = tabName;
        UpdateStartupTabChecks();
        SaveState();
    }

    private void ApplyStartupTabSelection()
    {
        var page = _tabs.TabPages.Cast<TabPage>().FirstOrDefault(t => t.Text == _startupTab);
        if (page is not null)
        {
            _tabs.SelectedTab = page;
            if (_startupTab == "Favoritter")
            {
                _favoritesSubTab = _startupFavoritesSubTab;
                foreach (TabPage favoritesPage in _favoritesSubTabs.TabPages)
                {
                    if (favoritesPage.Text == _favoritesSubTab)
                    {
                        _favoritesSubTabs.SelectedTab = favoritesPage;
                        break;
                    }
                }
            }
        }
    }

    private void SetBufferSize(BufferSizePreset preset)
    {
        _bufferSizePreset = preset;
        UpdateBufferSizeChecks();
        SaveState();
        ShowTemporaryStatus($"{L("Bufferstørrelse", "Buffer size")}: {GetBufferSizeLabel(_bufferSizePreset)}", 2000);
    }

    private void UpdateBufferSizeChecks()
    {
        _bufferSizeSmallButton.Checked = _bufferSizePreset == BufferSizePreset.Small;
        _bufferSizeMediumButton.Checked = _bufferSizePreset == BufferSizePreset.Medium;
        _bufferSizeLargeButton.Checked = _bufferSizePreset == BufferSizePreset.Large;
    }

    private string GetBufferSizeLabel(BufferSizePreset preset)
    {
        return preset switch
        {
            BufferSizePreset.Small => "Lille",
            BufferSizePreset.Medium => "Mellem",
            BufferSizePreset.Large => "Stor",
            _ => "Mellem"
        };
    }

    private int GetBufferDurationMilliseconds()
    {
        return _bufferSizePreset switch
        {
            BufferSizePreset.Small => 1000,
            BufferSizePreset.Medium => 3000,
            BufferSizePreset.Large => 6000,
            _ => 3000
        };
    }

    private Media CreatePlaybackMedia(string playbackUrl, string? displayTitle = null)
    {
        var media = new Media(_libVlc, new Uri(playbackUrl));
        var bufferMs = GetBufferDurationMilliseconds();
        media.AddOption($":network-caching={bufferMs}");
        media.AddOption($":live-caching={bufferMs}");
        media.AddOption($":file-caching={bufferMs}");
        media.AddOption(":no-video-title-show");
        media.AddOption(":avcodec-hw=none");
        ApplyPlaybackMediaDisplayTitle(media, displayTitle);
        return media;
    }

    private static void ApplyPlaybackMediaDisplayTitle(Media media, string? displayTitle)
    {
        var title = NormalizePlaybackDisplayTitle(displayTitle);
        if (string.IsNullOrWhiteSpace(title))
        {
            return;
        }

        media.AddOption($":meta-title={title}");
        media.SetMeta(MetadataType.Title, title);
    }

    private static string? NormalizePlaybackDisplayTitle(string? displayTitle)
    {
        return string.IsNullOrWhiteSpace(displayTitle)
            ? null
            : Regex.Replace(displayTitle.Trim(), @"\s+", " ");
    }

    private void ConfigureSplitterSafe()
    {
        if (_splitConfigured)
        {
            return;
        }

        var fixedListWidth = GetFixedListPanelWidth();
        _layout.Panel1MinSize = fixedListWidth;
        _layout.Panel2MinSize = MinimumVideoPanelWidth;
        _layout.IsSplitterFixed = true;
        _layout.FixedPanel = FixedPanel.Panel1;
        var maxLeft = _layout.Width - _layout.Panel2MinSize;
        var safe = Math.Max(_layout.Panel1MinSize, Math.Min(fixedListWidth, maxLeft));

        if (safe >= _layout.Panel1MinSize)
        {
            SetSplitterDistanceSafely(_layout, safe);
            _splitConfigured = true;
            EnsureVideoPanelFullyVisible();
        }
    }

    private void EnsureVideoPanelFullyVisible()
    {
        if (_layout.Panel1Collapsed || _layout.Panel2Collapsed)
        {
            return;
        }

        var requiredWidth = Math.Max(MinimumVideoPanelWidth, _layout.Panel2MinSize);
        if (_layout.Orientation == Orientation.Horizontal)
        {
            return;
        }

        var maxLeft = Math.Max(_layout.Panel1MinSize, _layout.Width - requiredWidth);
        if (_layout.SplitterDistance > maxLeft)
        {
            SetSplitterDistanceSafely(_layout, maxLeft);
        }
    }

    private void BuildMenu()
    {
        _menu.Dock = DockStyle.None;
        _menu.AutoSize = false;
        _settingsMenu.ToolTipText = "Indstillinger";
        _settingsMenu.AutoSize = false;
        _settingsMenu.Size = new Size(SearchMenuColumnWidth, 28);
        _settingsMenu.DisplayStyle = ToolStripItemDisplayStyle.Image;
        _settingsMenu.ImageAlign = ContentAlignment.MiddleCenter;
        _menu.MenuActivate += (_, _) => SuppressPlaybackPointerInputBriefly();
        _menu.MenuDeactivate += (_, _) => SuppressPlaybackPointerInputBriefly();
        _settingsMenu.DropDownOpened += (_, _) => SuppressPlaybackPointerInputBriefly();
        _settingsMenu.DropDownClosed += (_, _) => SuppressPlaybackPointerInputBriefly();
        _settingsMenu.DropDownOpening += (_, e) =>
        {
            if (WindowState == FormWindowState.Maximized)
            {
                return;
            }

            BeginInvokeIfReady(() =>
            {
                _settingsMenu.HideDropDown();
                MaximizeFromHeaderButton();
            });
        };
        _addPlaylistButton.Click += async (_, _) => await AddPlaylistAsync();
        _editPlaylistButton.Click += async (_, _) => await EditPlaylistAsync();
        _credentialsButton.DropDownItems.Add(_addPlaylistButton);
        _credentialsButton.DropDownItems.Add(_editPlaylistButton);
        _refreshPlaylistNowButton.Text = "Opdatér nu";
        _refreshPlaylistNowButton.DropDownOpening += (_, _) => PopulateRefreshPlaylistNowMenu();
        _refreshPlaylistOnStartupButton.Text = "Opdatér ved opstart";
        _refreshPlaylistOnStartupButton.DropDownOpening += (_, _) => PopulateRefreshPlaylistStartupMenu();
        _refreshPlaylistMenu.DropDownItems.Add(_refreshPlaylistNowButton);
        _refreshPlaylistMenu.DropDownItems.Add(_refreshPlaylistOnStartupButton);

        _addEpgSourceButton.Click += (_, _) => AddTvGuideSource();
        _editEpgSourceButton.Click += (_, _) => EditTvGuideSources();
        _refreshEpgNowButton.Text = "Opdatér nu";
        _refreshEpgNowButton.DropDownOpening += (_, _) => PopulateRefreshEpgNowMenu();
        _refreshEpgOnStartupButton.Text = "Opdatér ved opstart";
        _refreshEpgOnStartupButton.DropDownOpening += (_, _) => PopulateRefreshEpgStartupMenu();
        _refreshEpgRefreshMenu.DropDownItems.Add(_refreshEpgNowButton);
        _refreshEpgRefreshMenu.DropDownItems.Add(_refreshEpgOnStartupButton);
        _refreshEpgMenu.DropDownItems.Add(_addEpgSourceButton);
        _refreshEpgMenu.DropDownItems.Add(_editEpgSourceButton);
        _refreshEpgMenu.DropDownItems.Add(_refreshEpgRefreshMenu);
        _importSettingsButton.Click += (_, _) => ImportStreamingAndTvGuideSettings();
        _exportSettingsButton.Click += (_, _) => ExportStreamingAndTvGuideSettings();
        _importExportSettingsMenu.DropDownItems.Add(_importSettingsButton);
        _importExportSettingsMenu.DropDownItems.Add(_exportSettingsButton);
        _sportsEventsButton.Click += (_, _) => ShowSportsEventsSearchDialog();
        _findSportsStreamButton.Click += async (_, _) => await ShowSportsStreamBrowserAsync();
        ApplyRefreshMenuTextColor();
        _epgTimezoneMinusButton.Click += (_, _) => AdjustEpgTimezoneHours(-1);
        _epgTimezonePlusButton.Click += (_, _) => AdjustEpgTimezoneHours(1);
        _epgTimezoneLocationButton.Click += async (_, _) => await ShowTimezoneLocationDialogAsync();
        _epgTimezoneCurrentLabel.Enabled = false;
        _epgTimezoneMenu.DropDownItems.Add(_epgTimezoneLocationButton);
        _epgTimezoneMenu.DropDownItems.Add(new ToolStripSeparator());
        _epgTimezoneMenu.DropDownItems.Add(_epgTimezoneMinusButton);
        _epgTimezoneMenu.DropDownItems.Add(_epgTimezonePlusButton);
        _epgTimezoneMenu.DropDownItems.Add(new ToolStripSeparator());
        _epgTimezoneMenu.DropDownItems.Add(_epgTimezoneCurrentLabel);
        UpdateEpgTimezoneMenuText();
        _bufferSizeSmallButton.CheckOnClick = true;
        _bufferSizeMediumButton.CheckOnClick = true;
        _bufferSizeLargeButton.CheckOnClick = true;
        _bufferSizeSmallButton.Click += (_, _) => SetBufferSize(BufferSizePreset.Small);
        _bufferSizeMediumButton.Click += (_, _) => SetBufferSize(BufferSizePreset.Medium);
        _bufferSizeLargeButton.Click += (_, _) => SetBufferSize(BufferSizePreset.Large);
        _bufferSizeMenu.DropDownItems.Add(_bufferSizeSmallButton);
        _bufferSizeMenu.DropDownItems.Add(_bufferSizeMediumButton);
        _bufferSizeMenu.DropDownItems.Add(_bufferSizeLargeButton);
        UpdateBufferSizeChecks();
        _toggleSidebarButton.CheckOnClick = true;
        _toggleSidebarButton.Checked = !_sidebarNavExpanded;
        _toggleSidebarButton.CheckedChanged += (_, _) =>
        {
            _sidebarNavExpanded = !_toggleSidebarButton.Checked;
            if (!_isLoadingState)
            {
                ApplySidebarNavState();
                SaveState();
            }
        };
        _scheduledRecordingsButton.Click += (_, _) => ShowScheduledRecordingsDialog();
        _recordingFolderButton.Click += (_, _) => BeginInvokeIfReady(ChooseRecordingFolder);
        _expiryNotificationButton.CheckOnClick = true;
        _expiryNotificationButton.Checked = _showExpiryNotifications;
        _expiryNotificationButton.CheckedChanged += (_, _) =>
        {
            _showExpiryNotifications = _expiryNotificationButton.Checked;
            if (!_showExpiryNotifications)
            {
                HideExpiryWarningImage();
                HideSubscriptionExpiryPopup();
            }

            SaveState();
        };
        _testExpiryNotificationButton.Click += (_, _) =>
        {
            ShowExpiryWarningImage(3, 10000);
            ShowSubscriptionExpiryPopup(3);
        };
        _checkExpiryButton.Click += async (_, _) => await ShowCheckExpiryDialogAsync();
        _importFavoritesButton.Click += (_, _) => ImportFavorites();
        _exportFavoritesButton.Click += (_, _) => ExportFavorites();
        _compactFavoritesViewButton.CheckOnClick = true;
        _compactFavoritesViewButton.Checked = _compactFavoritesView;
        _compactFavoritesViewButton.CheckedChanged += (_, _) =>
        {
            _compactFavoritesView = _compactFavoritesViewButton.Checked;
            if (_isLoadingState)
            {
                return;
            }

            _favoriteCurrentProgramTitleCache.Clear();
            SaveState();
            InvalidateListWidthCache(_favoritesSimpleList);
            _ = RefreshFavoritesGridAsync(loadEpgDetails: false, rebuildTimeline: false);
        };
        _showCurrentProgramInFavoritesButton.CheckOnClick = true;
        _showCurrentProgramInFavoritesButton.Checked = _showCurrentProgramInFavorites;
        _showCurrentProgramInFavoritesButton.CheckedChanged += (_, _) =>
        {
            _showCurrentProgramInFavorites = _showCurrentProgramInFavoritesButton.Checked;
            _favoriteCurrentProgramTitleCache.Clear();
            SaveState();
            InvalidateListWidthCache(_favoritesSimpleList);
            UpdateListHorizontalExtent(_favoritesSimpleList);
            _favoritesSimpleList.Invalidate();
        };
        _autoPlayNextEpisodeButton.CheckOnClick = true;
        _autoPlayNextEpisodeButton.Checked = _autoPlayNextEpisode;
        _autoPlayNextEpisodeButton.CheckedChanged += (_, _) =>
        {
            _autoPlayNextEpisode = _autoPlayNextEpisodeButton.Checked;
            SaveState();
        };
        _localVideosEnableButton.CheckOnClick = true;
        _localVideosEnableButton.Checked = _localVideosEnabled;
        _localVideosEnableButton.CheckedChanged += (_, _) => ToggleLocalVideosFromMenu();
        _localVideosChooseFolderButton.Click += (_, _) => ChooseLocalVideosFolderFromMenu();
        BuildDefaultTrackMenus();
        _hideCategoriesButton.Click += (_, _) => EditHiddenCategories();
        _hideTabsButton.CheckOnClick = true;
        _hideTabsButton.Checked = _hideTabsShowFavoritesOnly;
        _hideTabsButton.CheckedChanged += (_, _) =>
        {
            _hideTabsShowFavoritesOnly = _hideTabsButton.Checked;
            if (!_isLoadingState)
            {
                ApplyHideTabsMode();
            }
        };
        _hideChannelLogosButton.CheckOnClick = true;
        _hideChannelLogosButton.Checked = _hideChannelLogos;
        _hideChannelLogosButton.CheckedChanged += (_, _) =>
        {
            _hideChannelLogos = _hideChannelLogosButton.Checked;
            InvalidateListWidthCache(_favoritesSimpleList);
            UpdateListHorizontalExtent(_favoritesSimpleList);
            SaveState();
            _ = RefreshFavoritesGridAsync(loadEpgDetails: false);
        };
        _showLogoScreenButton.CheckOnClick = true;
        _showLogoScreenButton.Checked = _showLogoScreen;
        _showLogoScreenButton.CheckedChanged += (_, _) =>
        {
            if (_isLoadingState)
            {
                return;
            }

            _showLogoScreen = _showLogoScreenButton.Checked;
            if (!_showLogoScreen)
            {
                HideStartupScreenImage();
            }
            else
            {
                ShowIdleScreenImageIfNeeded();
            }
            SaveState();
        };
        _simpleTabsButton.CheckOnClick = true;
        _simpleTabsButton.Checked = _simpleTabs;
        _simpleTabsButton.CheckedChanged += (_, _) =>
        {
            if (_isLoadingState)
            {
                return;
            }

            _simpleTabs = _simpleTabsButton.Checked;
            ApplySidebarNavState();
            UpdateTabButtonStates();
            SaveState();
        };
        _resetWatchedEpisodesButton.Click += (_, _) => ResetWatchedEpisodes();
        _showChannelsTabButton.CheckOnClick = true;
        _showMoviesTabButton.CheckOnClick = true;
        _showSeriesTabButton.CheckOnClick = true;
        _showChannelsTabButton.Checked = _showChannelsTab;
        _showMoviesTabButton.Checked = _showMoviesTab;
        _showSeriesTabButton.Checked = _showSeriesTab;
        _showChannelsTabButton.CheckedChanged += (_, _) =>
        {
            _showChannelsTab = _showChannelsTabButton.Checked;
            ApplyTabVisibility();
            SaveState();
        };
        _showMoviesTabButton.CheckedChanged += (_, _) =>
        {
            _showMoviesTab = _showMoviesTabButton.Checked;
            ApplyTabVisibility();
            SaveState();
        };
        _showSeriesTabButton.CheckedChanged += (_, _) =>
        {
            _showSeriesTab = _showSeriesTabButton.Checked;
            ApplyTabVisibility();
            SaveState();
        };
        _refreshAllButton.Font = new Font(_refreshAllButton.Font, FontStyle.Bold);
        _refreshAllButton.Click += async (_, _) => await RefreshAllAsync();
        _playOnStartupButton.CheckOnClick = true;
        _playOnStartupButton.Checked = _playOnStartup;
        _playOnStartupButton.CheckedChanged += (_, _) =>
        {
            if (_isLoadingState)
            {
                return;
            }

            _playOnStartup = _playOnStartupButton.Checked;
            if (!_playOnStartup && !_mediaPlayer.IsPlaying)
            {
                ShowStartupScreenImage();
            }
            SaveState();
        };
        _startupChannels.Click += (_, _) => SetStartupTab("Kanaler");
        _startupMovies.Click += (_, _) => SetStartupTab("Film");
        _startupSeries.Click += (_, _) => SetStartupTab("Serier");
        _startupLocalVideos.Click += (_, _) => SetStartupTab("Lokale videoer");
        _startupFavorites.Click += (_, _) => SetStartupTab("Favoritter");
        _startupFavoritesChannels.Click += (_, _) => SetStartupFavoriteTabAndSubTab("Kanaler");
        _startupFavoritesMovies.Click += (_, _) => SetStartupFavoriteTabAndSubTab("Film");
        _startupFavoritesSeries.Click += (_, _) => SetStartupFavoriteTabAndSubTab("Serier");
        _startupSplashEnabledButton.CheckOnClick = true;
        _startupSplashEnabledButton.Checked = _showStartupSplash;
        _startupSplashEnabledButton.CheckedChanged += (_, _) =>
        {
            if (_isLoadingState)
            {
                return;
            }

            _showStartupSplash = _startupSplashEnabledButton.Checked;
            SaveState();
        };
        _showAppBannerButton.CheckOnClick = true;
        _showAppBannerButton.Checked = _showAppBanner;
        _showAppBannerButton.CheckedChanged += (_, _) =>
        {
            if (_isLoadingState)
            {
                return;
            }

            _showAppBanner = _showAppBannerButton.Checked;
            ApplyAppLogoVisibility();
            SaveState();
        };
        _startupSplashImageButton.Click += (_, _) => ChooseStartupSplashImage();
        _startupSplashUseDefaultButton.Click += (_, _) => UseDefaultStartupSplash();
        _languageDanishButton.Click += (_, _) => SetAppLanguage(AppLanguage.Danish);
        _languageEnglishButton.Click += (_, _) => SetAppLanguage(AppLanguage.English);
        _appIconButton.Click += (_, _) => ChooseAppIconImage();
        _appLogoButton.Click += (_, _) => ChooseAppLogoImage();
        UpdateStartupSplashModeChecks();

        _startupTabMenu.DropDownItems.Add(_startupChannels);
        _startupTabMenu.DropDownItems.Add(_startupMovies);
        _startupTabMenu.DropDownItems.Add(_startupSeries);
        _startupTabMenu.DropDownItems.Add(_startupLocalVideos);
        _startupTabMenu.DropDownItems.Add(_startupFavorites);
        _startupFavorites.DropDownItems.Add(_startupFavoritesChannels);
        _startupFavorites.DropDownItems.Add(_startupFavoritesMovies);
        _startupFavorites.DropDownItems.Add(_startupFavoritesSeries);
        _languageMenu.DropDownItems.Add(_languageDanishButton);
        _languageMenu.DropDownItems.Add(_languageEnglishButton);


        ConfigureWindowsViewMenu();

        _credentialsButton.DropDownItems.Add(_refreshPlaylistMenu);
        _settingsMenu.DropDownItems.Add(_refreshAllButton);
        _settingsMenu.DropDownItems.Add(_credentialsButton);
        _settingsMenu.DropDownItems.Add(_refreshEpgMenu);
        _settingsMenu.DropDownItems.Add(_importExportSettingsMenu);
        _settingsMenu.DropDownItems.Add(_sportsEventsButton);
        _settingsMenu.DropDownItems.Add(_findSportsStreamButton);
        _recordingMenu.DropDownItems.Add(_scheduledRecordingsButton);
        _recordingMenu.DropDownItems.Add(_recordingFolderButton);
        _settingsMenu.DropDownItems.Add(_recordingMenu);
        _notificationsMenu.DropDownItems.Add(_expiryNotificationButton);
        _notificationsMenu.DropDownItems.Add(_testExpiryNotificationButton);
        _clearChannelFavoritesButton.Click += (_, _) => ClearFavoritesByType("kanaler", IsChannelFavorite);
        _clearMovieFavoritesButton.Click += (_, _) => ClearFavoritesByType("film", item => item.ItemType == PlaylistItemType.Movie);
        _clearSeriesFavoritesButton.Click += (_, _) => ClearFavoritesByType("serier", item => item.ItemType == PlaylistItemType.Series);
        _clearFavoritesMenu.DropDownOpening += (_, _) =>
        {
            _clearChannelFavoritesButton.Enabled = _favorites.Any(IsChannelFavorite);
            _clearMovieFavoritesButton.Enabled = _favorites.Any(item => item.ItemType == PlaylistItemType.Movie);
            _clearSeriesFavoritesButton.Enabled = _favorites.Any(item => item.ItemType == PlaylistItemType.Series);
        };
        _clearFavoritesMenu.DropDownItems.Add(_clearChannelFavoritesButton);
        _clearFavoritesMenu.DropDownItems.Add(_clearMovieFavoritesButton);
        _clearFavoritesMenu.DropDownItems.Add(_clearSeriesFavoritesButton);
        _favoritesTransferMenu.DropDownItems.Add(_importFavoritesButton);
        _favoritesTransferMenu.DropDownItems.Add(_exportFavoritesButton);
        _favoritesTransferMenu.DropDownItems.Add(_clearFavoritesMenu);
        _favoritesTransferMenu.DropDownItems.Add(new ToolStripSeparator());
        _favoritesTransferMenu.DropDownItems.Add(_compactFavoritesViewButton);
        _favoritesTransferMenu.DropDownItems.Add(_showCurrentProgramInFavoritesButton);
        _favoritesTransferMenu.DropDownItems.Add(_autoPlayNextEpisodeButton);
        _favoritesTransferMenu.DropDownItems.Add(_resetWatchedEpisodesButton);
        _settingsMenu.DropDownItems.Add(_favoritesTransferMenu);
        _localVideosMenu.DropDownItems.Add(_localVideosEnableButton);
        _localVideosMenu.DropDownItems.Add(_localVideosChooseFolderButton);
        _settingsMenu.DropDownItems.Add(_localVideosMenu);
        _hideMenu.DropDownItems.Add(_hideCategoriesButton);
        _hideMenu.DropDownItems.Add(_hideChannelLogosButton);
        _hideMenu.DropDownItems.Add(_hideTabsButton);
        _settingsMenu.DropDownItems.Add(_hideMenu);
        _settingsMenu.DropDownItems.Add(new ToolStripSeparator());
        _settingsMenu.DropDownItems.Add(_startupTabMenu);
        _settingsMenu.DropDownItems.Add(_playOnStartupButton);
        _settingsMenu.DropDownItems.Add(_subtitleDefaultsMenu);
        _settingsMenu.DropDownItems.Add(_audioDefaultsMenu);
        _settingsMenu.DropDownItems.Add(_bufferSizeMenu);
        _settingsMenu.DropDownItems.Add(_notificationsMenu);
        _settingsMenu.DropDownItems.Add(_checkExpiryButton);
        _settingsMenu.DropDownItems.Add(_epgTimezoneMenu);
        _settingsMenu.DropDownItems.Add(_languageMenu);
        _settingsMenu.DropDownItems.Add(new ToolStripSeparator());
        _clearCacheButton.Click += async (_, _) => await ClearAppCacheAndRestartAsync();
        _resetAppButton.Click += async (_, _) => await ResetAppAndRestartAsync();
        ApplyDestructiveSettingsMenuTextColors();
        _settingsMenu.DropDownItems.Add(_startupSplashEnabledButton);
        _settingsMenu.DropDownItems.Add(_showAppBannerButton);
        _settingsMenu.DropDownItems.Add(_showLogoScreenButton);
        _settingsMenu.DropDownItems.Add(_windowsViewMenu);
        _settingsMenu.DropDownItems.Add(_clearCacheButton);
        _settingsMenu.DropDownItems.Add(_resetAppButton);
        _menu.Items.Add(_settingsMenu);

        UpdateStartupTabChecks();
        UpdateRecordingFolderMenuText();

        _epgProgramToolTip.ShowAlways = true;
        _epgProgramToolTip.AutoPopDelay = 10000;
        _epgProgramToolTip.InitialDelay = 250;
        _epgProgramToolTip.ReshowDelay = 100;
        _playlistItemToolTip.ShowAlways = true;
        _playlistItemToolTip.AutoPopDelay = 12000;
        _playlistItemToolTip.InitialDelay = 300;
        _playlistItemToolTip.ReshowDelay = 100;
        _epgScrollAnimationTimer.Interval = 16;
        _epgScrollAnimationTimer.Tick += (_, _) => AnimateEpgScroll();
    }

    private void BuildTabHost()
    {
        _tabHost.Dock = DockStyle.Fill;
        _tabHost.Margin = Padding.Empty;
        _tabHost.Padding = Padding.Empty;
        _tabHost.ColumnCount = 1;
        _tabHost.RowCount = 2;
        _tabHost.ColumnStyles.Clear();
        _tabHost.RowStyles.Clear();
        _tabHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _tabHost.RowStyles.Add(new RowStyle(SizeType.Absolute, SidebarNavButtonHeight));
        _tabHost.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _tabHost.Controls.Clear();

        BuildSidebarNav();
        _tabHost.Controls.Add(_sidebarNav, 0, 0);
        _tabHost.Controls.Add(_tabs, 0, 1);
        ApplySidebarNavState();
    }

    private int GetListPaneLeftMargin()
    {
        return 0;
    }

    private void BuildSidebarNav()
    {
        EnableDoubleBuffering(_sidebarNav);
        _sidebarNav.Dock = DockStyle.Fill;
        _sidebarNav.Margin = Padding.Empty;
        _sidebarNav.Padding = Padding.Empty;

        ConfigureSidebarTabButton(_channelsTabButton, L("TV", "TV"), SidebarChannelsImageFileName, () => { });
        ConfigureSidebarTabButton(_moviesTabButton, "Film", SidebarMoviesImageFileName, () => { });
        ConfigureSidebarTabButton(_seriesTabButton, "Serier", SidebarSeriesImageFileName, () => { });
        ConfigureSidebarTabButton(_localVideosTabButton, "Lokale", SidebarLocalVideosImageFileName, () =>
        {
            if (_localVideosTabPage is not null)
            {
                _tabs.SelectedTab = _localVideosTabPage;
                ResetLocalVideosToRoot();
            }
        });
        _localVideosTabButton.Visible = _localVideosEnabled;
        AttachSidebarListScopeMenu(_channelsTabButton, "Kanaler", () =>
        {
            if (_channelsTabPage is not null)
            {
                _tabs.SelectedTab = _channelsTabPage;
                ResetChannelsToRoot();
            }
        }, () => ShowFavoriteSidebarTab("Kanaler"));
        AttachSidebarListScopeMenu(_moviesTabButton, "Film", () =>
        {
            if (_moviesTabPage is not null)
            {
                _tabs.SelectedTab = _moviesTabPage;
                ResetMoviesToRoot();
            }
        }, () => ShowFavoriteSidebarTab("Film"));
        AttachSidebarListScopeMenu(_seriesTabButton, "Serier", () =>
        {
            if (_seriesTabPage is not null)
            {
                _tabs.SelectedTab = _seriesTabPage;
                ResetSeriesToRoot();
            }
        }, () => ShowFavoriteSidebarTab("Serier"));

        ConfigureTabButton(_favoritesTabButton, "Favoritter", () =>
        {
            if (_simpleMode || _simpleTabs)
            {
                ShowFavoriteSidebarTab("Kanaler");
                return;
            }

            if (_favoritesTabPage is not null)
            {
                _tabs.SelectedTab = _favoritesTabPage;
            }
        }, emphasize: true);

        ConfigureSidebarTabButton(_favoriteChannelsSubTabButton, "TV (Favoritter)", SidebarFavoriteChannelsImageFileName, () => ShowFavoriteSidebarTab("Kanaler"), useFavoriteAccent: true);
        _favoriteChannelsSubTabButton.MouseUp += FavoriteChannelsSubTabButtonMouseUp;
        ConfigureSidebarTabButton(_favoriteMoviesSubTabButton, "Film (Favoritter)", SidebarFavoriteMoviesImageFileName, () => ShowFavoriteSidebarTab("Film"), useFavoriteAccent: true);
        ConfigureSidebarTabButton(_favoriteSeriesSubTabButton, "Serier (Favoritter)", SidebarFavoriteSeriesImageFileName, () => ShowFavoriteSidebarTab("Serier"), useFavoriteAccent: true);
        ConfigureSidebarIconButton(_sidebarSportStreamButton, L("Find sport-stream", "Find sports stream"), SportStreamButtonImageFileName, () => _ = ShowSportsStreamBrowserAsync());
        ConfigureSidebarIconButton(_sidebarTvGuideSearchButton, L("Søg i TV-Guide", "Search TV Guide"), SearchLabelImageFileName, ShowSportsEventsSearchDialog);
        ConfigureSidebarIconButton(_sidebarTvGuideButton, "TV-Guide", TvGuideButtonImageFileName, () => _ = ShowTvGuideAsync());
        ConfigureSidebarIconButton(_sidebarAddButton, L("Tilføj", "Add"), SidebarAddButtonImageFileName, ShowSidebarAddMenu);
        ConfigureSidebarUtilityButton(_sidebarSportStreamButton, SidebarUtilitySportId);
        ConfigureSidebarUtilityButton(_sidebarTvGuideSearchButton, SidebarUtilitySearchId);
        ConfigureSidebarUtilityButton(_sidebarTvGuideButton, SidebarUtilityTvGuideId);

        LayoutMainNavigationButtons();
    }

    private void LayoutMainNavigationButtons()
    {
        if (_simpleMode)
        {
            LayoutSimpleModeNavigationButtons();
            return;
        }

        if (_simpleTabs)
        {
            LayoutSimpleTabsNavigationButtons();
            return;
        }

        var columnCount = _localVideosEnabled ? 4 : 3;
        _sidebarNav.SuspendLayout();
        try
        {
            _sidebarNav.ColumnCount = columnCount;
            _sidebarNav.RowCount = 1;
            _sidebarNav.ColumnStyles.Clear();
            _sidebarNav.RowStyles.Clear();
            for (var i = 0; i < columnCount; i++)
            {
                _sidebarNav.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / columnCount));
            }

            _sidebarNav.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            _sidebarNav.Controls.Clear();
            _channelsTabButton.Text = string.Empty;
            _moviesTabButton.Text = string.Empty;
            _seriesTabButton.Text = string.Empty;
            _localVideosTabButton.Text = string.Empty;
            _favoritesTabButton.Text = string.Empty;
            _favoriteChannelsSubTabButton.Text = string.Empty;
            _favoriteMoviesSubTabButton.Text = string.Empty;
            _favoriteSeriesSubTabButton.Text = string.Empty;
            _sidebarNav.Controls.Add(_channelsTabButton, 0, 0);
            _sidebarNav.Controls.Add(_moviesTabButton, 1, 0);
            _sidebarNav.Controls.Add(_seriesTabButton, 2, 0);
            _localVideosTabButton.Visible = _localVideosEnabled;
            if (_localVideosEnabled)
            {
                _sidebarNav.Controls.Add(_localVideosTabButton, 3, 0);
            }
        }
        finally
        {
            _sidebarNav.ResumeLayout(performLayout: true);
        }
    }

    private void LayoutSimpleTabsNavigationButtons()
    {
        var showFavoritesSubTabs = _tabs.SelectedTab?.Text == "Favoritter";
        var topColumnCount = _localVideosEnabled ? 4 : 3;
        _sidebarNav.SuspendLayout();
        try
        {
            _sidebarNav.ColumnCount = Math.Max(topColumnCount, 3);
            _sidebarNav.RowCount = showFavoritesSubTabs ? 3 : 2;
            _sidebarNav.ColumnStyles.Clear();
            _sidebarNav.RowStyles.Clear();
            for (var i = 0; i < _sidebarNav.ColumnCount; i++)
            {
                _sidebarNav.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / _sidebarNav.ColumnCount));
            }

            _sidebarNav.RowStyles.Add(new RowStyle(SizeType.Absolute, GetSimpleModeTabRowHeight()));
            _sidebarNav.RowStyles.Add(new RowStyle(SizeType.Absolute, GetSimpleModeTabRowHeight()));
            if (showFavoritesSubTabs)
            {
                _sidebarNav.RowStyles.Add(new RowStyle(SizeType.Absolute, GetSimpleModeTabRowHeight()));
            }
            _sidebarNav.Controls.Clear();
            _channelsTabButton.Text = "TV";
            _moviesTabButton.Text = "Film";
            _seriesTabButton.Text = "Serier";
            _localVideosTabButton.Text = "Lokale";
            _localVideosTabButton.TextAlign = ContentAlignment.MiddleCenter;
            _localVideosTabButton.ImageAlign = ContentAlignment.MiddleCenter;
            _localVideosTabButton.TextImageRelation = TextImageRelation.Overlay;
            _favoritesTabButton.Text = "Favoritter";
            _favoriteChannelsSubTabButton.Text = "TV";
            _favoriteMoviesSubTabButton.Text = "Film";
            _favoriteSeriesSubTabButton.Text = "Serier";
            _sidebarNav.Controls.Add(_channelsTabButton, 0, 0);
            _sidebarNav.Controls.Add(_moviesTabButton, 1, 0);
            _sidebarNav.Controls.Add(_seriesTabButton, 2, 0);
            _localVideosTabButton.Visible = _localVideosEnabled;
            if (_localVideosEnabled)
            {
                _sidebarNav.Controls.Add(_localVideosTabButton, 3, 0);
            }

            _favoritesTabButton.Visible = true;
            _sidebarNav.Controls.Add(_favoritesTabButton, 0, 1);
            _sidebarNav.SetColumnSpan(_favoritesTabButton, _sidebarNav.ColumnCount);
            ConfigureTabButtonRow(_favoritesSubTabsRow, 3);
            _favoritesSubTabsRow.Visible = showFavoritesSubTabs;
            _favoriteChannelsSubTabButton.Visible = showFavoritesSubTabs;
            _favoriteMoviesSubTabButton.Visible = showFavoritesSubTabs;
            _favoriteSeriesSubTabButton.Visible = showFavoritesSubTabs;
            if (showFavoritesSubTabs)
            {
                _favoriteSeriesSubTabButton.Text = "Serie";
                _favoritesSubTabsRow.Controls.Add(_favoriteChannelsSubTabButton, 0, 0);
                _favoritesSubTabsRow.Controls.Add(_favoriteMoviesSubTabButton, 1, 0);
                _favoritesSubTabsRow.Controls.Add(_favoriteSeriesSubTabButton, 2, 0);
                _sidebarNav.Controls.Add(_favoritesSubTabsRow, 0, 2);
                _sidebarNav.SetColumnSpan(_favoritesSubTabsRow, _sidebarNav.ColumnCount);
            }
        }
        finally
        {
            _sidebarNav.ResumeLayout(performLayout: true);
        }
    }

    private void LayoutSimpleModeNavigationButtons()
    {
        _sidebarNav.SuspendLayout();
        try
        {
            _sidebarNav.ColumnCount = 3;
            _sidebarNav.RowCount = 2;
            _sidebarNav.ColumnStyles.Clear();
            _sidebarNav.RowStyles.Clear();
            for (var i = 0; i < 3; i++)
            {
                _sidebarNav.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
            }

            var tabRowHeight = GetSimpleModeTabRowHeight();
            _sidebarNav.RowStyles.Add(new RowStyle(SizeType.Absolute, tabRowHeight));
            _sidebarNav.RowStyles.Add(new RowStyle(SizeType.Absolute, tabRowHeight));
            _sidebarNav.Controls.Clear();
            _sidebarNav.Controls.Add(_channelsTabButton, 0, 0);
            _sidebarNav.Controls.Add(_moviesTabButton, 1, 0);
            _sidebarNav.Controls.Add(_seriesTabButton, 2, 0);
            _sidebarNav.Controls.Add(_favoritesTabButton, 0, 1);
            _sidebarNav.SetColumnSpan(_favoritesTabButton, 3);
            _localVideosTabButton.Visible = false;
            _favoritesTabButton.Visible = true;
        }
        finally
        {
            _sidebarNav.ResumeLayout(performLayout: true);
        }
    }

    private static int GetSimpleModeTabRowHeight()
    {
        return 36;
    }

    private void LayoutSidebarUtilityButtons()
    {
        foreach (var button in new[] { _sidebarSportStreamButton, _sidebarTvGuideSearchButton, _sidebarTvGuideButton, _sidebarAddButton })
        {
            _sidebarNav.Controls.Remove(button);
        }

        var row = 5;
        foreach (var id in _sidebarUtilityButtonOrder.Where(id => !_hiddenSidebarUtilityButtons.Contains(id)))
        {
            if (row >= 8)
            {
                break;
            }

            _sidebarNav.RowStyles[row].Height = SidebarNavButtonHeight;
            _sidebarNav.Controls.Add(GetSidebarUtilityButton(id), 0, row);
            row++;
        }

        while (row < 8)
        {
            _sidebarNav.RowStyles[row].Height = 0;
            row++;
        }

        _sidebarNav.RowStyles[8].Height = SidebarNavButtonHeight;
        _sidebarNav.Controls.Add(_sidebarAddButton, 0, 8);
        _sidebarAddButton.BringToFront();
    }

    private Button GetSidebarUtilityButton(string id) => id switch
    {
        SidebarUtilitySportId => _sidebarSportStreamButton,
        SidebarUtilitySearchId => _sidebarTvGuideSearchButton,
        SidebarUtilityTvGuideId => _sidebarTvGuideButton,
        _ => _sidebarTvGuideButton
    };

    private string GetSidebarUtilityLabel(string id) => id switch
    {
        SidebarUtilitySportId => L("Find sport-stream", "Find sports stream"),
        SidebarUtilitySearchId => L("Søg i TV-Guide", "Search TV Guide"),
        SidebarUtilityTvGuideId => "TV-Guide",
        _ => id
    };

    private void ShowSidebarAddMenu()
    {
        _sidebarAddMenu.Items.Clear();
        foreach (var id in new[] { SidebarUtilityTvGuideId, SidebarUtilitySearchId, SidebarUtilitySportId })
        {
            var item = new ToolStripMenuItem(GetSidebarUtilityLabel(id))
            {
                Checked = !_hiddenSidebarUtilityButtons.Contains(id),
                CheckOnClick = true
            };
            item.Click += (_, _) =>
            {
                if (item.Checked)
                {
                    _hiddenSidebarUtilityButtons.Remove(id);
                    if (!_sidebarUtilityButtonOrder.Contains(id))
                    {
                        _sidebarUtilityButtonOrder.Add(id);
                    }
                }
                else
                {
                    _hiddenSidebarUtilityButtons.Add(id);
                }

                LayoutSidebarUtilityButtons();
                SaveState();
            };
            _sidebarAddMenu.Items.Add(item);
        }

        ApplyContextMenuTheme(_sidebarAddMenu);
        _sidebarAddMenu.Show(_sidebarAddButton, new Point(0, _sidebarAddButton.Height));
    }

    private void ConfigureSidebarUtilityButton(Button button, string id)
    {
        button.AllowDrop = true;
        button.ContextMenuStrip = CreateSidebarUtilityContextMenu(id);
        button.MouseDown += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                _draggedSidebarUtilityButtonId = id;
                _sidebarUtilityDragStartPoint = e.Location;
            }
        };
        button.MouseMove += (_, e) =>
        {
            if (e.Button != MouseButtons.Left || _draggedSidebarUtilityButtonId != id)
            {
                return;
            }

            var dragSize = SystemInformation.DragSize;
            var dragBounds = new Rectangle(
                _sidebarUtilityDragStartPoint.X - (dragSize.Width / 2),
                _sidebarUtilityDragStartPoint.Y - (dragSize.Height / 2),
                dragSize.Width,
                dragSize.Height);
            if (!dragBounds.Contains(e.Location))
            {
                button.DoDragDrop(id, DragDropEffects.Move);
            }
        };
        button.DragEnter += (_, e) =>
        {
            e.Effect = e.Data?.GetDataPresent(typeof(string)) == true ? DragDropEffects.Move : DragDropEffects.None;
        };
        button.DragDrop += (_, e) =>
        {
            var draggedId = e.Data?.GetData(typeof(string)) as string ?? _draggedSidebarUtilityButtonId;
            if (string.IsNullOrWhiteSpace(draggedId) || draggedId == id)
            {
                return;
            }

            _sidebarUtilityButtonOrder.Remove(draggedId);
            var targetIndex = Math.Max(0, _sidebarUtilityButtonOrder.IndexOf(id));
            _sidebarUtilityButtonOrder.Insert(targetIndex, draggedId);
            LayoutSidebarUtilityButtons();
            SaveState();
        };
    }

    private ContextMenuStrip CreateSidebarUtilityContextMenu(string id)
    {
        var menu = CreateContextMenuStrip();
        menu.Items.Add(L("Frigør", "Unpin"), null, (_, _) =>
        {
            _hiddenSidebarUtilityButtons.Add(id);
            LayoutSidebarUtilityButtons();
            SaveState();
        });
        return menu;
    }

    private void ConfigureSidebarIconButton(Button button, string accessibleName, string imageFileName, Action onClick)
    {
        button.Text = string.Empty;
        button.AccessibleName = accessibleName;
        button.Dock = DockStyle.Fill;
        button.Margin = Padding.Empty;
        button.Padding = Padding.Empty;
        button.AutoSize = false;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.UseVisualStyleBackColor = false;
        button.BackColor = _darkMode ? DarkSurface : SystemColors.Control;
        button.FlatAppearance.BorderColor = button.BackColor;
        button.FlatAppearance.MouseOverBackColor = button.BackColor;
        button.FlatAppearance.MouseDownBackColor = _darkMode ? DarkAccent : SystemColors.ControlDark;
        button.TextAlign = ContentAlignment.MiddleCenter;
        button.ImageAlign = ContentAlignment.MiddleCenter;
        button.Image = GetButtonImage(imageFileName, SidebarIconScale);
        button.Cursor = Cursors.Hand;
        button.Tag = imageFileName;
        button.Click += (_, _) => onClick();
    }

    private void ConfigureSidebarTabButton(Button button, string accessibleName, string imageFileName, Action onClick, bool useFavoriteAccent = false)
    {
        button.Text = string.Empty;
        button.AccessibleName = L(accessibleName, accessibleName);
        button.Dock = DockStyle.Fill;
        button.Margin = Padding.Empty;
        button.Padding = Padding.Empty;
        button.AutoSize = false;
        button.UseCompatibleTextRendering = false;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 1;
        button.UseVisualStyleBackColor = false;
        button.TextAlign = ContentAlignment.MiddleCenter;
        button.ImageAlign = ContentAlignment.MiddleCenter;
        button.TextImageRelation = TextImageRelation.Overlay;
        button.Image = GetButtonImage(imageFileName, SidebarIconScale);
        button.Cursor = Cursors.Hand;
        button.Tag = useFavoriteAccent;
        button.Click += (_, _) => onClick();
    }


    private Image? GetListScopeMenuImage(string fileName)
    {
        return GetButtonImage(fileName, 0.75f);
    }


    private void ApplyListScopeMenuTheme(ContextMenuStrip menu)
    {
        var backColor = DarkInput;
        menu.BackColor = backColor;
        menu.ForeColor = DarkText;
        menu.Renderer = new ListScopeMenuRenderer(backColor);
        foreach (ToolStripItem item in menu.Items)
        {
            item.BackColor = backColor;
            item.ForeColor = DarkText;
        }
    }

    private void AttachSidebarListScopeMenu(Button button, string tabName, Action showAll, Action showFavorites)
    {
        var menu = CreateContextMenuStrip();
        menu.ImageScalingSize = new Size(20, 20);
        menu.Opening += (_, _) => ApplyListScopeMenuTheme(menu);
        ApplyListScopeMenuTheme(menu);
        menu.Items.Add(new ToolStripMenuItem(L("Favoritter", "Favorites"), GetListScopeMenuImage("fav.png"), (_, _) => showFavorites()));
        menu.Items.Add(new ToolStripMenuItem(L("Hele listen", "Full list"), GetListScopeMenuImage("list.png"), (_, _) => showAll()));
        foreach (ToolStripItem item in menu.Items)
        {
            item.Font = new Font(menu.Font.FontFamily, menu.Font.Size * 1.215f, FontStyle.Regular);
        }
        button.Click += (_, _) =>
        {
            if (_simpleMode || _simpleTabs)
            {
                showAll();
                return;
            }

            if (!menu.Visible && button.Visible && button.Enabled)
            {
                menu.Show(button, new Point(0, button.Height));
            }
        };
    }

    private void ShowFavoriteSidebarTab(string tabName)
    {
        if (_favoritesTabPage is not null)
        {
            _tabs.SelectedTab = _favoritesTabPage;
            SelectFavoritesSubTab(tabName);
        }
    }

    private static void ConfigureTabButtonRow(TableLayoutPanel row, int columns)
    {
        row.Dock = DockStyle.Fill;
        row.Margin = Padding.Empty;
        row.Padding = Padding.Empty;
        row.RowCount = 1;
        row.ColumnCount = columns;
        row.ColumnStyles.Clear();
        row.RowStyles.Clear();
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        for (var i = 0; i < columns; i++)
        {
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / columns));
        }

        row.Controls.Clear();
    }

    private void ConfigureTabButton(Button button, string text, Action onClick, bool emphasize = false)
    {
        button.Text = text;
        button.Dock = DockStyle.Fill;
        button.Margin = Padding.Empty;
        button.Padding = Padding.Empty;
        button.AutoSize = false;
        button.UseCompatibleTextRendering = false;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 1;
        button.UseVisualStyleBackColor = false;
        button.TextAlign = ContentAlignment.MiddleCenter;
        button.ImageAlign = ContentAlignment.MiddleCenter;
        button.TextImageRelation = TextImageRelation.Overlay;
        button.Font = emphasize
            ? new Font(Font.FontFamily, Font.Size * 1.1f, FontStyle.Bold)
            : new Font(Font.FontFamily, Font.Size, FontStyle.Regular);
        button.Click += (_, _) => onClick();
    }

    private void BuildTabs()
    {
        BuildTabHost();

        _tabs.Dock = DockStyle.Fill;
        _tabs.Margin = Padding.Empty;
        _tabs.Padding = Point.Empty;
        _tabs.SizeMode = TabSizeMode.Fixed;
        _tabs.ItemSize = new Size(1, 1);
        _channelsTabPage = CreateChannelsTab();
        _moviesTabPage = CreateMoviesTab();
        _seriesTabPage = CreateSeriesTab();
        _localVideosTabPage = CreateLocalVideosTab();
        _favoritesTabPage = CreateFavoritesTab();
        ApplyTabVisibility();
        if (_favoritesTabPage is not null && !_tabs.TabPages.Contains(_favoritesTabPage))
        {
            _tabs.TabPages.Add(_favoritesTabPage);
        }
        _tabs.SelectedIndexChanged += async (_, _) => await HandleTabChangedSafelyAsync();

        foreach (var list in new[] { _channelsList, _moviesList, _seriesList, _seriesSeasonsList, _seriesEpisodesList, _channelCategoriesList })
        {
            list.Dock = DockStyle.Fill;
            list.Font = new Font(Font.FontFamily, 10);
            ConfigureCleanListBox(list);
            list.MouseMove += PlaylistListMouseMove;
            list.MouseLeave += PlaylistListMouseLeave;
        }
        foreach (var list in new[] { _moviesList })
        {
            list.DoubleClick += async (_, _) => await PlaySelectedAsync();
        }
        _channelsList.DoubleClick += async (_, _) => await HandleChannelsListActionAsync();
        _seriesList.DoubleClick += async (_, _) => await HandleSeriesListActionAsync();
        AttachEnterKeyAction(_channelsList, HandleChannelsListActionAsync);
        AttachEnterKeyAction(_moviesList, PlaySelectedAsync);
        AttachEnterKeyAction(_seriesList, HandleSeriesListActionAsync);

        _playChannelContextMenuItem.Click += async (_, _) => await PlaySelectedAsync();
        BuildChannelFavoriteListMenu(_toggleFavoriteMenuItem, AddSelectedToChannelFavoriteList);
        BuildChannelFavoriteListMenu(_addChannelCategoryToFavoritesMenuItem, AddSelectedChannelCategoryToFavorites);
        _channelContextMenu.Items.Add(_playChannelContextMenuItem);
        _channelContextMenu.Items.Add(_toggleFavoriteMenuItem);
        _channelContextMenu.Items.Add(_addChannelCategoryToFavoritesMenuItem);
        _channelContextMenu.Items.Add(_showChannelEpgMenuItem);
        _showChannelEpgMenuItem.Click += async (_, _) => await ShowSelectedChannelEpgAsync();
        _channelContextMenu.Opening += (_, e) =>
        {
            if (_channelsList.SelectedItem is CategoryListItem selectedCategory)
            {
                _playChannelContextMenuItem.Visible = false;
                _toggleFavoriteMenuItem.Visible = false;
                _showChannelEpgMenuItem.Visible = false;
                _addChannelCategoryToFavoritesMenuItem.Visible = true;
                UpdateChannelFavoriteListMenu(_addChannelCategoryToFavoritesMenuItem, listIndex => GetChannelsForCategory(selectedCategory).Any(x => !IsFavoriteInChannelList(x, listIndex)));
                return;
            }

            if (_channelsList.SelectedItem is not PlaylistItem selected)
            {
                e.Cancel = true;
                return;
            }

            _playChannelContextMenuItem.Visible = true;
            _playChannelContextMenuItem.Enabled = true;
            _toggleFavoriteMenuItem.Visible = true;
            _showChannelEpgMenuItem.Visible = true;
            _addChannelCategoryToFavoritesMenuItem.Visible = false;
            _toggleFavoriteMenuItem.Text = L("Tilføj til favoritter", "Add to favorites");
            UpdateChannelFavoriteListMenu(_toggleFavoriteMenuItem, listIndex => !IsFavoriteInChannelList(selected, listIndex));
            _showChannelEpgMenuItem.Enabled = selected.ItemType is PlaylistItemType.Live or PlaylistItemType.Favorite;
        };
        _playMovieContextMenuItem.Click += async (_, _) => await PlaySelectedAsync();
        _toggleMovieFavoriteMenuItem.Click += (_, _) => ToggleSelectedFavorite();
        _addMovieCategoryToFavoritesMenuItem.Click += (_, _) => AddSelectedMovieCategoryToFavorites();
        _downloadContextMenu.Items.Add(_playMovieContextMenuItem);
        _downloadContextMenu.Items.Add(_toggleMovieFavoriteMenuItem);
        _downloadContextMenu.Items.Add(_addMovieCategoryToFavoritesMenuItem);
        _downloadContextMenu.Items.Add(L("Download", "Download"), null, async (_, _) => await DownloadSelectedAsync());
        _downloadContextMenu.Opening += (_, e) =>
        {
            if (_moviesList.SelectedItem is not PlaylistItem selectedMovie)
            {
                e.Cancel = true;
                return;
            }

            _playMovieContextMenuItem.Visible = true;
            _playMovieContextMenuItem.Enabled = true;
            _toggleMovieFavoriteMenuItem.Text = IsFavorite(selectedMovie)
                ? L("Fjern fra favoritter", "Remove from favorites")
                : L("Tilføj til favoritter", "Add to favorites");
            _addMovieCategoryToFavoritesMenuItem.Visible = false;
        };

        _playSeriesContextMenuItem.Click += async (_, _) => await PlaySelectedAsync();
        _toggleSeriesFavoriteMenuItem.Click += (_, _) => AddSelectedSeriesContextToFavorites();
        _addSeriesCategoryToFavoritesMenuItem.Click += (_, _) => AddSelectedSeriesCategoryToFavorites();
        _seriesContextMenu.Items.Add(_playSeriesContextMenuItem);
        _seriesContextMenu.Items.Add(_toggleSeriesFavoriteMenuItem);
        _seriesContextMenu.Items.Add(_addSeriesCategoryToFavoritesMenuItem);
        _seriesDownloadMenuItem.Click += async (_, _) => await DownloadSelectedAsync();
        _seriesDownloadAllMenuItem.Click += async (_, _) => await DownloadSelectedSeriesGroupAsync();
        _seriesContextMenu.Items.Add(_seriesDownloadMenuItem);
        _seriesContextMenu.Items.Add(_seriesDownloadAllMenuItem);
        _seriesContextMenu.Opening += (_, e) =>
        {
            _playSeriesContextMenuItem.Visible = false;
            _addSeriesCategoryToFavoritesMenuItem.Visible = false;
            _seriesDownloadAllMenuItem.Visible = true;
            if (_seriesList.SelectedItem is string selectedSeason)
            {
                IReadOnlyList<PlaylistItem> seasonEpisodes = !string.IsNullOrWhiteSpace(selectedSeason)
                    && _seriesEpisodesBySeason.TryGetValue(selectedSeason, out var foundEpisodes)
                    ? foundEpisodes
                    : Array.Empty<PlaylistItem>();
                var hasEpisodes = seasonEpisodes.Count > 0;
                _toggleSeriesFavoriteMenuItem.Visible = true;
                _toggleSeriesFavoriteMenuItem.Text = L("Tilføj sæson til favoritter", "Add season to favorites");
                _toggleSeriesFavoriteMenuItem.Enabled = seasonEpisodes.Any(x => !IsFavorite(x));
                _seriesDownloadMenuItem.Visible = false;
                _seriesDownloadAllMenuItem.Text = L("Download sæson", "Download season");
                _seriesDownloadAllMenuItem.Enabled = hasEpisodes;
                return;
            }

            if (_seriesList.SelectedItem is not PlaylistItem selectedSeries)
            {
                e.Cancel = true;
                return;
            }

            _toggleSeriesFavoriteMenuItem.Visible = true;
            if (selectedSeries.ItemType == PlaylistItemType.Series && string.IsNullOrWhiteSpace(selectedSeries.Url))
            {
                _toggleSeriesFavoriteMenuItem.Text = L("Tilføj serie til favoritter", "Add series to favorites");
                _toggleSeriesFavoriteMenuItem.Enabled = !IsFavorite(selectedSeries);
                _seriesDownloadMenuItem.Visible = false;
                _seriesDownloadAllMenuItem.Visible = true;
                _seriesDownloadAllMenuItem.Text = L("Download serie", "Download series");
                _seriesDownloadAllMenuItem.Enabled = true;
                return;
            }

            _playSeriesContextMenuItem.Visible = true;
            _playSeriesContextMenuItem.Enabled = true;
            _toggleSeriesFavoriteMenuItem.Text = L("Tilføj episode til favoritter", "Add episode to favorites");
            _toggleSeriesFavoriteMenuItem.Enabled = !IsFavorite(selectedSeries);
            _seriesDownloadMenuItem.Visible = true;
            _seriesDownloadMenuItem.Text = L("Download episode", "Download episode");
            _seriesDownloadMenuItem.Enabled = CanDownloadSelectedSeriesItem();
            _seriesDownloadAllMenuItem.Visible = false;
        };

        AttachRightClickMenu(_channelsList, _channelContextMenu);
        AttachRightClickMenu(_moviesList, _downloadContextMenu);
        AttachRightClickMenu(_seriesList, _seriesContextMenu);

        _playLocalVideoContextMenuItem.Click += (_, _) => HandleLocalVideosListAction();
        _localVideosContextMenu.Items.Add(_playLocalVideoContextMenuItem);
        _localVideosContextMenu.Opening += (_, e) =>
        {
            if (_localVideosList.SelectedItem is not LocalVideoBrowserItem selected || selected.IsMessage || selected.IsDirectory)
            {
                e.Cancel = true;
                return;
            }

            _playLocalVideoContextMenuItem.Visible = true;
            _playLocalVideoContextMenuItem.Enabled = true;
        };
        AttachRightClickMenu(_localVideosList, _localVideosContextMenu);

        _favoritesGrid.Dock = DockStyle.Fill;
        ConfigureCleanGrid(_favoritesGrid);
        _favoritesGrid.AllowUserToAddRows = false;
        _favoritesGrid.RowHeadersVisible = false;
        _favoritesGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _favoritesGrid.MultiSelect = false;
        _favoritesGrid.Columns.Add("name", "Kanal");
        _favoritesGrid.Columns.Add("epg", "TV-Guide");
        _favoritesGrid.Columns[0].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        _favoritesGrid.Columns[1].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        _favoritesGrid.Font = new Font(Font.FontFamily, 11f);
        _favoritesGrid.DefaultCellStyle.Font = _favoritesGrid.Font;
        _favoritesGrid.ColumnHeadersDefaultCellStyle.Font = _favoritesGrid.Font;
        _favoritesGrid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0 && _favoritesGrid.Rows[e.RowIndex].Tag is PlaylistItem favorite)
            {
                await PlayFavoriteAsync(favorite);
            }
        };
        _favoritesGrid.KeyDown += async (_, e) =>
        {
            if (e.KeyCode != Keys.Enter)
            {
                return;
            }

            e.Handled = true;
            e.SuppressKeyPress = true;
            if (_favoritesGrid.CurrentRow?.Tag is PlaylistItem favorite)
            {
                await PlayFavoriteAsync(favorite);
            }
        };
        _favoritesGrid.MouseDown += FavoritesGridMouseDown;
        _favoritesGrid.MouseWheel += HandleFavoritesGridMouseWheel;
        _favoritesGrid.MouseMove += FavoritesGridMouseMove;
        _favoritesGrid.DragOver += FavoritesGridDragOver;
        _favoritesGrid.DragDrop += FavoritesGridDragDrop;
        _favoritesGrid.DragLeave += (_, _) => ClearFavoritesGridDropIndicator();
        _favoritesGrid.Paint += FavoritesGridPaintDropIndicator;
        _favoritesGrid.AllowDrop = true;

        _showFavoriteEpgMenuItem.Font = new Font(_showFavoriteEpgMenuItem.Font, FontStyle.Bold);
        _showFavoriteTimelineEpgMenuItem.Font = new Font(_showFavoriteTimelineEpgMenuItem.Font, FontStyle.Bold);

        _favoritesContextMenu.Items.Add(_showFavoriteEpgMenuItem);
        _favoritesContextMenu.Items.Add(L("Omdøb", "Rename"), null, (_, _) => RenameSelectedFavorite());
        _favoritesContextMenu.Items.Add(_showFavoriteOriginalNameMenuItem);
        _favoritesContextMenu.Items.Add(_setFavoriteImageMenuItem);
        _favoritesContextMenu.Items.Add(_removeFavoriteImageMenuItem);
        _favoritesContextMenu.Items.Add(L("Flyt op", "Move up"), null, (_, _) => MoveSelectedFavorite(-1));
        _favoritesContextMenu.Items.Add(L("Flyt ned", "Move down"), null, (_, _) => MoveSelectedFavorite(1));
        _favoritesContextMenu.Items.Add(_insertFavoriteEpgMenuItem);
        _favoritesContextMenu.Items.Add(_resetFavoriteEpgMenuItem);
        _favoritesContextMenu.Items.Add(new ToolStripSeparator());
        _favoritesContextMenu.Items.Add(L("Fjern fra favoritter", "Remove from favorites"), null, (_, _) => RemoveSelectedFavorite());
        _favoritesContextMenu.Opening += (_, _) =>
        {
            _showFavoriteOriginalNameMenuItem.Enabled = GetSelectedFavoriteForEditing() is not null;
            _showFavoriteEpgMenuItem.Enabled = CanShowSelectedFavoriteEpg();
            _insertFavoriteEpgMenuItem.Enabled = CanCustomizeSelectedFavoriteEpg();
            _resetFavoriteEpgMenuItem.Enabled = CanResetSelectedFavoriteEpg();
            _setFavoriteImageMenuItem.Enabled = CanEditSelectedFavoriteImage();
            _removeFavoriteImageMenuItem.Enabled = CanRemoveSelectedFavoriteImage();
        };
        _favoritesGrid.ContextMenuStrip = _favoritesContextMenu;

        _favoriteTimelineContextMenu.Items.Add(_showFavoriteTimelineEpgMenuItem);
        _favoriteTimelineContextMenu.Items.Add(L("Omdøb", "Rename"), null, (_, _) => RenameSelectedFavorite());
        _favoriteTimelineContextMenu.Items.Add(_showFavoriteTimelineOriginalNameMenuItem);
        _favoriteTimelineContextMenu.Items.Add(_setFavoriteTimelineImageMenuItem);
        _favoriteTimelineContextMenu.Items.Add(_removeFavoriteTimelineImageMenuItem);
        _favoriteTimelineContextMenu.Items.Add(L("Flyt op", "Move up"), null, (_, _) => MoveSelectedFavorite(-1));
        _favoriteTimelineContextMenu.Items.Add(L("Flyt ned", "Move down"), null, (_, _) => MoveSelectedFavorite(1));
        _favoriteTimelineContextMenu.Items.Add(_insertFavoriteEpgMenuItem);
        _favoriteTimelineContextMenu.Items.Add(_resetFavoriteEpgMenuItem);
        _favoriteTimelineContextMenu.Items.Add(new ToolStripSeparator());
        _favoriteTimelineContextMenu.Items.Add(L("Fjern fra favoritter", "Remove from favorites"), null, (_, _) => RemoveSelectedFavorite());
        _favoriteTimelineContextMenu.Opening += (_, e) =>
        {
            if (_favoritesSimpleHost.Visible && GetSelectedFavoriteForEditing() is null)
            {
                e.Cancel = true;
                return;
            }

            _showFavoriteTimelineOriginalNameMenuItem.Enabled = GetSelectedFavoriteForEditing() is not null;
            _showFavoriteTimelineEpgMenuItem.Enabled = CanShowSelectedFavoriteEpg();
            _insertFavoriteEpgMenuItem.Enabled = CanCustomizeSelectedFavoriteEpg();
            _resetFavoriteEpgMenuItem.Enabled = CanResetSelectedFavoriteEpg();
            _setFavoriteTimelineImageMenuItem.Enabled = CanEditSelectedFavoriteImage();
            _removeFavoriteTimelineImageMenuItem.Enabled = CanRemoveSelectedFavoriteImage();
        };
        _showFavoriteOriginalNameMenuItem.Click += (_, _) => ShowSelectedFavoriteOriginalName();
        _showFavoriteTimelineOriginalNameMenuItem.Click += (_, _) => ShowSelectedFavoriteOriginalName();
        _showFavoriteEpgMenuItem.Click += async (_, _) => await ShowSelectedFavoriteEpgAsync();
        _showFavoriteTimelineEpgMenuItem.Click += async (_, _) => await ShowSelectedFavoriteEpgAsync();
        _insertFavoriteEpgMenuItem.Click += (_, _) => InsertSelectedFavoriteEpg();
        _resetFavoriteEpgMenuItem.Click += (_, _) => ResetSelectedFavoriteEpg();
        _setFavoriteImageMenuItem.Click += (_, _) => SetSelectedFavoriteImage();
        _removeFavoriteImageMenuItem.Click += (_, _) => RemoveSelectedFavoriteImage();
        _setFavoriteTimelineImageMenuItem.Click += (_, _) => SetSelectedFavoriteImage();
        _removeFavoriteTimelineImageMenuItem.Click += (_, _) => RemoveSelectedFavoriteImage();
    }

    private void DrawTabItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _tabs.TabPages.Count)
        {
            return;
        }

        var tabPage = _tabs.TabPages[e.Index];
        var selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        var bounds = GetFilledTabBounds(_tabs, e);
        var back = _darkMode
            ? (selected ? DarkAccent : DarkPanel)
            : (selected ? SystemColors.ControlLightLight : SystemColors.Control);
        var fore = _darkMode ? DarkText : SystemColors.ControlText;
        var separator = _darkMode ? DarkBorder : Color.Silver;

        using var baseBg = new SolidBrush(_darkMode ? DarkPanel : SystemColors.Control);
        e.Graphics.FillRectangle(baseBg, e.Bounds);

        using var bg = new SolidBrush(back);
        e.Graphics.FillRectangle(bg, bounds);
        using var tabFont = new Font(Font.FontFamily, Font.Size * 1.08f, FontStyle.Bold);
        TextRenderer.DrawText(e.Graphics, tabPage.Text, tabFont, bounds, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);

        using var separatorPen = new Pen(separator);
        if (e.Index < _tabs.TabPages.Count - 1)
        {
            e.Graphics.DrawLine(separatorPen, bounds.Right - 1, bounds.Top + 5, bounds.Right - 1, bounds.Bottom - 5);
        }

        e.Graphics.DrawLine(separatorPen, bounds.Left, bounds.Bottom - 1, bounds.Right, bounds.Bottom - 1);
    }

    private void FavoritesSubTabsMouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Right)
        {
            return;
        }

        for (var i = 0; i < _favoritesSubTabs.TabPages.Count; i++)
        {
            if (_favoritesSubTabs.GetTabRect(i).Contains(e.Location) && _favoritesSubTabs.TabPages[i].Text == "Kanaler")
            {
                ShowFavoriteChannelListContextMenu(_favoritesSubTabs, e.Location);
                return;
            }
        }
    }

    private void FavoriteChannelsSubTabButtonMouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
        {
            ShowFavoriteChannelListContextMenu(_favoriteChannelsSubTabButton, e.Location);
        }
    }

    private void ShowFavoriteChannelListContextMenu(Control owner, Point location)
    {
        _favoriteChannelListContextMenu.Items.Clear();
        for (var listIndex = 1; listIndex <= 3; listIndex++)
        {
            var captured = listIndex;
            var item = new ToolStripMenuItem($"Favoritliste {listIndex}")
            {
                Checked = _activeChannelFavoriteList == listIndex
            };
            item.Click += (_, _) => SelectChannelFavoriteList(captured);
            _favoriteChannelListContextMenu.Items.Add(item);
        }

        _favoriteChannelListContextMenu.Show(owner, location);
    }

    private void SelectChannelFavoriteList(int listIndex)
    {
        _activeChannelFavoriteList = Math.Clamp(listIndex, 1, 3);
        _favoritesSubTab = "Kanaler";
        _favoritesPageIndex = 0;
        ShowFavoriteSidebarTab("Kanaler");
        _ = RefreshFavoritesGridAsync(loadEpgDetails: false);
        SaveState();
    }

    private void BuildChannelFavoriteListMenu(ToolStripMenuItem parent, Action<int> action)
    {
        parent.DropDownItems.Clear();
        for (var listIndex = 1; listIndex <= 3; listIndex++)
        {
            var captured = listIndex;
            parent.DropDownItems.Add($"Favoritliste {listIndex}", null, (_, _) => action(captured));
        }
    }

    private void UpdateChannelFavoriteListMenu(ToolStripMenuItem parent, Func<int, bool> enabledFactory)
    {
        parent.Enabled = false;
        for (var i = 0; i < parent.DropDownItems.Count; i++)
        {
            var listIndex = i + 1;
            parent.DropDownItems[i].Enabled = enabledFactory(listIndex);
            parent.Enabled |= parent.DropDownItems[i].Enabled;
        }
    }

    private void DrawFavoritesSubTabItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _favoritesSubTabs.TabPages.Count)
        {
            return;
        }

        var selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        var bounds = GetFilledTabBounds(_favoritesSubTabs, e);
        var back = _darkMode
            ? (selected ? DarkAccent : DarkPanel)
            : (selected ? SystemColors.Highlight : SystemColors.Control);
        var fore = _darkMode
            ? DarkText
            : (selected ? Color.White : SystemColors.ControlText);
        var separator = _darkMode ? DarkBorder : Color.Silver;

        using var baseBg = new SolidBrush(_darkMode ? DarkPanel : SystemColors.Control);
        e.Graphics.FillRectangle(baseBg, e.Bounds);

        using var bg = new SolidBrush(back);
        e.Graphics.FillRectangle(bg, bounds);
        TextRenderer.DrawText(
            e.Graphics,
            _favoritesSubTabs.TabPages[e.Index].Text,
            _favoritesSubTabs.Font,
            bounds,
            fore,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);

        using var separatorPen = new Pen(separator);
        if (e.Index < _favoritesSubTabs.TabPages.Count - 1)
        {
            e.Graphics.DrawLine(separatorPen, bounds.Right - 1, bounds.Top + 5, bounds.Right - 1, bounds.Bottom - 5);
        }

        e.Graphics.DrawLine(separatorPen, bounds.Left, bounds.Bottom - 1, bounds.Right, bounds.Bottom - 1);
    }

    private static Rectangle GetFilledTabBounds(TabControl tabControl, DrawItemEventArgs e)
    {
        var tabHeight = tabControl.ItemSize.Height > 0 ? tabControl.ItemSize.Height : e.Bounds.Height;
        return new Rectangle(e.Bounds.Left, 0, e.Bounds.Width, tabHeight);
    }

    private void FavoritesGridMouseDown(object? sender, MouseEventArgs e)
    {
        var hit = _favoritesGrid.HitTest(e.X, e.Y);
        if (hit.RowIndex >= 0)
        {
            _favoritesGrid.ClearSelection();
            _favoritesGrid.Rows[hit.RowIndex].Selected = true;
            _favoritesGrid.CurrentCell = _favoritesGrid.Rows[hit.RowIndex].Cells[0];
            if (e.Button == MouseButtons.Left && e.Clicks == 1)
            {
                _favoritesGridDragIndex = hit.RowIndex;
                _favoritesGridDragStartPoint = e.Location;
            }
            else
            {
                _favoritesGridDragIndex = -1;
            }
        }
    }

    private void FavoritesGridMouseMove(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || _favoritesGridDragIndex < 0 || _favoritesGridDragIndex >= _favoritesGrid.Rows.Count)
        {
            return;
        }

        if (IsWithinDragThreshold(_favoritesGridDragStartPoint, e.Location))
        {
            return;
        }

        if (_favoritesGrid.Rows[_favoritesGridDragIndex].Tag is PlaylistItem item)
        {
            _favoritesGrid.DoDragDrop(item, DragDropEffects.Move);
        }
    }

    private void FavoritesGridDragOver(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetDataPresent(typeof(PlaylistItem)) != true)
        {
            e.Effect = DragDropEffects.None;
            ClearFavoritesGridDropIndicator();
            return;
        }

        e.Effect = DragDropEffects.Move;
        var client = _favoritesGrid.PointToClient(new Point(e.X, e.Y));
        var insertIndex = GetFavoritesGridInsertionIndex(client);
        if (_favoritesGridDragInsertIndex != insertIndex)
        {
            _favoritesGridDragInsertIndex = insertIndex;
            _favoritesGrid.Invalidate();
        }
    }

    private void FavoritesGridDragDrop(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetData(typeof(PlaylistItem)) is not PlaylistItem item)
        {
            ClearFavoritesGridDropIndicator();
            return;
        }

        var sourceIndex = FindFavoriteIndex(item);
        if (sourceIndex < 0)
        {
            ClearFavoritesGridDropIndicator();
            return;
        }

        var scopedFavorites = GetScopedFavorites().ToList();
        var targetIndex = GetFavoriteGlobalInsertionIndex(scopedFavorites, _favoritesGridDragInsertIndex < 0 ? scopedFavorites.Count : _favoritesGridDragInsertIndex);
        ClearFavoritesGridDropIndicator();
        MoveFavoriteToIndex(sourceIndex, targetIndex);
        _favoritesGridDragIndex = -1;
    }

    private static bool IsWithinDragThreshold(Point startPoint, Point currentPoint)
    {
        var dragSize = SystemInformation.DragSize;
        var dragRectangle = new Rectangle(
            startPoint.X - (dragSize.Width / 2),
            startPoint.Y - (dragSize.Height / 2),
            dragSize.Width,
            dragSize.Height);
        return dragRectangle.Contains(currentPoint);
    }

    private int GetFavoritesGridInsertionIndex(Point clientPoint)
    {
        if (_favoritesGrid.Rows.Count == 0)
        {
            return 0;
        }

        var hit = _favoritesGrid.HitTest(clientPoint.X, clientPoint.Y);
        if (hit.RowIndex < 0)
        {
            return clientPoint.Y < _favoritesGrid.ColumnHeadersHeight ? 0 : _favoritesGrid.Rows.Count;
        }

        var rowBounds = _favoritesGrid.GetRowDisplayRectangle(hit.RowIndex, false);
        return clientPoint.Y < rowBounds.Top + (rowBounds.Height / 2)
            ? hit.RowIndex
            : hit.RowIndex + 1;
    }

    private void FavoritesGridPaintDropIndicator(object? sender, PaintEventArgs e)
    {
        if (_favoritesGridDragInsertIndex < 0)
        {
            return;
        }

        var y = _favoritesGrid.ColumnHeadersHeight;
        if (_favoritesGrid.Rows.Count > 0)
        {
            if (_favoritesGridDragInsertIndex >= _favoritesGrid.Rows.Count)
            {
                var lastRow = _favoritesGrid.GetRowDisplayRectangle(_favoritesGrid.Rows.Count - 1, false);
                y = lastRow.Bottom;
            }
            else
            {
                y = _favoritesGrid.GetRowDisplayRectangle(_favoritesGridDragInsertIndex, false).Top;
            }
        }

        using var pen = new Pen(_darkMode ? DarkText : SystemColors.Highlight, 2);
        e.Graphics.DrawLine(pen, 0, y, _favoritesGrid.ClientSize.Width, y);
    }

    private void ClearFavoritesGridDropIndicator()
    {
        if (_favoritesGridDragInsertIndex < 0)
        {
            return;
        }

        _favoritesGridDragInsertIndex = -1;
        _favoritesGrid.Invalidate();
    }

    private static void AttachEnterKeyAction(ListBox list, Func<Task> action)
    {
        list.KeyDown += async (_, e) =>
        {
            if (e.KeyCode != Keys.Enter)
            {
                return;
            }

            e.Handled = true;
            e.SuppressKeyPress = true;
            await action();
        };
    }

    private void AttachRightClickMenu(ListBox list, ContextMenuStrip menu)
    {
        RegisterContextMenuTheme(menu);
        list.ContextMenuStrip = menu;
        list.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Right)
            {
                return;
            }

            var index = list.IndexFromPoint(e.Location);
            if (index >= 0)
            {
                list.SelectedIndex = index;
            }
        };
    }

    private void PlaylistListMouseMove(object? sender, MouseEventArgs e)
    {
        if (sender is not ListBox list)
        {
            return;
        }

        var index = list.IndexFromPoint(e.Location);
        if (index < 0 || index >= list.Items.Count)
        {
            HidePlaylistItemTooltip(list);
            return;
        }

        if (_hoveredListIndexes.TryGetValue(list, out var hoveredIndex) && hoveredIndex == index)
        {
            return;
        }

        _hoveredListIndexes[list] = index;
        var title = list.Items[index]?.ToString() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(title))
        {
            HidePlaylistItemTooltip(list);
            return;
        }

        _playlistItemToolTip.Show(title, list, e.Location.X + 16, e.Location.Y + 18, 10000);
    }

    private void PlaylistListMouseLeave(object? sender, EventArgs e)
    {
        if (sender is not ListBox list)
        {
            return;
        }

        HidePlaylistItemTooltip(list);
    }

    private void HidePlaylistItemTooltip(ListBox list)
    {
        _hoveredListIndexes.Remove(list);
        _playlistItemToolTip.Hide(list);
    }

    private Color GetPlayerBackdropColor() => _darkMode ? DarkSurface : SystemColors.Control;

    private void BuildVideoPanel()
    {
        _videoHost.Dock = DockStyle.Fill;
        _videoHost.Margin = Padding.Empty;
        _videoHost.Padding = Padding.Empty;
        _videoHost.BackColor = GetPlayerBackdropColor();
        _videoHost.BorderStyle = BorderStyle.None;
        _videoHost.TabStop = true;

        _videoSurfacePanel.Dock = DockStyle.None;
        _videoSurfacePanel.Margin = Padding.Empty;
        _videoSurfacePanel.Padding = Padding.Empty;
        _videoSurfacePanel.BackColor = Color.Black;
        _videoSurfacePanel.BorderStyle = BorderStyle.None;
        _videoSurfacePanel.TabStop = true;

        _playerControls.Dock = DockStyle.Bottom;
        _playerControls.Height = 96;
        _playerControls.MinimumSize = new Size(0, 88);
        _playerControls.Padding = new Padding(0);

        _playbackButtonsFlow.Dock = DockStyle.None;
        _playbackButtonsFlow.FlowDirection = FlowDirection.LeftToRight;
        _playbackButtonsFlow.WrapContents = false;
        _playbackButtonsFlow.AutoScroll = false;
        _playbackButtonsFlow.AutoSize = false;
        _playbackButtonsFlow.Margin = new Padding(0);

        _playbackButtonsContainer.Dock = DockStyle.Fill;
        _playbackButtonsContainer.MinimumSize = new Size(0, PlaybackIconButtonSize.Height + 8);
        _playbackButtonsContainer.Margin = new Padding(0);
        _playbackButtonsContainer.Padding = new Padding(0);
        _playbackButtonsContainer.Controls.Add(_playbackButtonsFlow);
        _playbackButtonsContainer.Controls.Add(_fullscreenButton);
        _playbackButtonsContainer.Controls.Add(_castButton);
        _playbackButtonsContainer.Controls.Add(_vlcButton);
        _playbackButtonsContainer.Controls.Add(_recordButton);
        _playbackButtonsContainer.Controls.Add(_recordButtonIndicatorLabel);
        _playbackButtonsContainer.Controls.Add(_tvGuideButton);
        _castButton.BringToFront();
        _vlcButton.BringToFront();
        _recordButton.BringToFront();
        _recordButtonIndicatorLabel.BringToFront();

        _playbackButtonsFlow.SizeChanged += (_, _) => SchedulePlaybackControlLayoutRefresh();
        _playbackButtonsContainer.Resize += (_, _) => SchedulePlaybackControlLayoutRefresh();
        _progressRow.VisibleChanged += (_, _) => SchedulePlaybackControlLayoutRefresh();
        _videoHost.Resize += (_, _) => UpdateNormalVideoSurfaceBounds();
        _playerControls.SizeChanged += (_, _) => UpdateNormalVideoSurfaceBounds();
        _playerControls.VisibleChanged += (_, _) => UpdateNormalVideoSurfaceBounds();
        _downloadProgressRow.VisibleChanged += (_, _) => UpdateNormalVideoSurfaceBounds();
        _statusLabel.VisibleChanged += (_, _) => UpdateNormalVideoSurfaceBounds();

        _subtitleButton.Text = "Undertekster";
        ConfigurePlaybackControlButton(_subtitleButton);
        ApplyPlaybackButtonImage(_subtitleButton, SubtitlesButtonImageFileName, L("Undertekster", "Subtitles"));
        _subtitleButton.Enabled = false;
        _subtitleButton.Click += (_, _) => ShowSubtitleMenu();

        _audioButton.Text = "Lydspor";
        ConfigurePlaybackControlButton(_audioButton);
        ApplyPlaybackButtonImage(_audioButton, AudioTrackButtonImageFileName, L("Lydspor", "Audio tracks"));
        _audioButton.Visible = true;
        _audioButton.Enabled = false;
        _audioButton.Click += (_, _) => ShowAudioMenu();

        _recordButton.Text = "Optag";
        ConfigureRecordButton();
        UpdateRecordButtonIcon();
        _recordButton.Enabled = false;
        _recordButton.Click += async (_, _) => await ToggleLiveRecordingAsync();
        ConfigureRecordButtonContextMenu();
        ConfigureRecordingIndicator(showIndicator: false);
        _recordButtonIndicatorLabel.Visible = false;

        _tvGuideButton.Text = "TV-Guide";
        _tvGuideButton.AccessibleName = "TV-Guide";
        _tvGuideButton.Visible = false;
        ConfigureTvGuideButton();
        _tvGuideButton.Click += async (_, _) => await ShowTvGuideAsync();

        _seeLiveButton.Text = "LIVE";
        _seeLiveButton.AccessibleName = "Se live";
        _seeLiveButton.Visible = false;
        ConfigureSeeLiveButton();
        _seeLiveButton.Click += (_, _) => ReturnToLivePlayback();

        ConfigurePlaybackIconButton();
        UpdatePlayPauseButtonText();
        _playPauseButton.Click += (_, _) =>
        {
            if (_localPictureSlideshowActive)
            {
                ToggleLocalPictureSlideshowPause();
                return;
            }

            TogglePlayPause();
        };

        _stopPlaybackButton.Text = "Stop";
        ConfigurePlaybackControlButton(_stopPlaybackButton);
        ApplyPlaybackButtonImage(_stopPlaybackButton, StopButtonImageFileName, L("Stop", "Stop"));
        _stopPlaybackButton.Enabled = false;
        _stopPlaybackButton.Click += (_, _) => StopPlaybackFromButton();

        _fullscreenButton.Text = "Fuld skærm";
        ConfigureFullscreenButton();
        _fullscreenButton.Click += (_, _) =>
        {
            ToggleVideoFullscreen();
        };

        _castButton.Text = "Cast";
        ConfigurePlaybackControlButton(_castButton);
        _castButton.AccessibleName = "Cast";
        _castButton.Click += (_, _) => ShowCastMenu();

        ConfigureVlcButton();
        _vlcButton.Click += async (_, _) => await ToggleVlcPlaybackAsync();
        UpdateVlcButtonState();

        _playPauseButton.AccessibleName = "Afspil";
        _volumeSlider.Width = 140;
        _volumeSlider.AutoSize = false;
        _volumeSlider.Height = 24;
        _volumeSlider.Minimum = VolumePercentMinimum;
        _volumeSlider.Maximum = VolumePercentMaximum;
        _volumeSlider.TickStyle = TickStyle.None;
        _volumeSlider.TabStop = false;
        _volumeSlider.Value = DefaultVolumePercent;
        _lastNonZeroVolume = DefaultVolumePercent;
        _mediaPlayer.Volume = MapVolumePercentToPlayerVolume(DefaultVolumePercent);
        _volumePercentLabel.AutoSize = false;
        _volumePercentLabel.Width = _volumeSlider.Width;
        _volumePercentLabel.Height = 18;
        _volumePercentLabel.TextAlign = ContentAlignment.MiddleCenter;
        _volumePercentLabel.Margin = new Padding(0, 2, 0, 0);
        _volumePercentLabel.ForeColor = Color.White;
        _volumePercentLabel.BackColor = Color.Transparent;
        UpdateVolumePercentLabel();
        _volumeSlider.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }
            SetTrackBarValueFromMousePosition(_volumeSlider, e.X);
        };
        _volumeSlider.Scroll += (_, _) => ApplyVolumeSliderChange(unmuteWhenVolumeAboveZero: true);
        _volumeSlider.ValueChanged += (_, _) => ApplyVolumeSliderChange(unmuteWhenVolumeAboveZero: true);
        _volumeSlider.PreviewKeyDown += (_, e) => e.IsInputKey = false;
        _volumeSlider.KeyDown += (_, e) =>
        {
            e.SuppressKeyPress = true;
            e.Handled = true;
        };
        _volumeSlider.MouseWheel += (_, e) =>
        {
            if (e is HandledMouseEventArgs handled)
            {
                handled.Handled = true;
            }
        };

        ConfigureMuteButton();
        _muteButton.Click += (_, _) => ToggleMuteFromButton();
        ApplyVolumeState();

        _progressSlider.Width = 260;
        _progressSlider.Minimum = 0;
        _progressSlider.Maximum = 1000;
        _progressSlider.TickStyle = TickStyle.None;
        _progressSlider.Visible = false;
        _progressSlider.TabStop = false;
        _progressSlider.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            SetTrackBarValueFromMousePosition(_progressSlider, e.X);
            _isScrubbing = true;
        };
        _progressSlider.MouseUp += (_, e) =>
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            _isScrubbing = false;
            if (_mediaPlayer.Length > 0)
            {
                var target = (long)(_progressSlider.Value / 1000.0 * _mediaPlayer.Length);
                _mediaPlayer.Time = target;
            }
        };

        _progressLabel.AutoSize = true;
        _progressLabel.Padding = new Padding(0);
        _progressLabel.Text = "00:00 / 00:00";
        _progressLabel.Visible = false;

        _progressRow.Dock = DockStyle.Top;
        _progressRow.Height = 36;
        _progressRow.ColumnCount = 2;
        _progressRow.Visible = false;
        _progressRow.Margin = new Padding(0);
        _progressRow.Padding = new Padding(8, 0, 8, 0);
        _progressRow.ColumnStyles.Clear();
        _progressRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _progressRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        _progressSlider.Dock = DockStyle.Fill;
        _progressSlider.Margin = new Padding(0, 0, 8, 0);
        _progressLabel.Dock = DockStyle.Fill;
        _progressLabel.MinimumSize = new Size(120, 0);
        _progressLabel.Margin = new Padding(0);
        _progressLabel.TextAlign = ContentAlignment.MiddleRight;
        ConfigurePlaybackControlButton(_localPicturePreviousButton);
        ApplyPlaybackButtonImage(_localPicturePreviousButton, PreviousPictureButtonImageFileName, L("Forrige", "Previous"));
        _localPicturePreviousButton.Visible = false;
        _localPicturePreviousButton.Click += (_, _) => ShowAdjacentLocalPicture(-1);
        ConfigurePlaybackControlButton(_localPictureNextButton);
        ApplyPlaybackButtonImage(_localPictureNextButton, NextPictureButtonImageFileName, L("Næste", "Next"));
        _localPictureNextButton.Visible = false;
        _localPictureNextButton.Click += (_, _) => ShowAdjacentLocalPicture(1);
        ConfigurePlaybackControlButton(_localPictureSlideshowButton);
        ApplyPlaybackButtonImage(_localPictureSlideshowButton, SlideshowButtonImageFileName, L("Slideshow", "Slideshow"));
        _localPictureSlideshowButton.Visible = false;
        _localPictureSlideshowButton.Click += (_, _) => ToggleLocalPictureSlideshow();
        _progressRow.Controls.Clear();
        _progressRow.Controls.Add(_progressSlider, 0, 0);
        _progressRow.Controls.Add(_progressLabel, 1, 0);

        _playbackButtonsFlow.Controls.Add(_localPicturePreviousButton);
        _playbackButtonsFlow.Controls.Add(_localPictureNextButton);
        _playbackButtonsFlow.Controls.Add(_localPictureSlideshowButton);
        _playbackButtonsFlow.Controls.Add(_seeLiveButton);
        _playbackButtonsFlow.Controls.Add(_playPauseButton);
        _playbackButtonsFlow.Controls.Add(_stopPlaybackButton);
        _playbackButtonsFlow.Controls.Add(_muteButton);
        _volumePanel.ColumnCount = 1;
        _volumePanel.RowCount = 2;
        _volumePanel.AutoSize = true;
        _volumePanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _volumePanel.Margin = new Padding(0, 0, PlaybackControlButtonGap, 0);
        _volumePanel.Padding = new Padding(0);
        _volumePanel.BackColor = Color.Transparent;
        _volumePanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _volumePanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _volumeSlider.Dock = DockStyle.Fill;
        _volumeSlider.Margin = new Padding(0);
        _volumePercentLabel.Dock = DockStyle.Fill;
        _volumePercentLabel.Margin = new Padding(0, 2, 0, 0);
        _volumePanel.Controls.Add(_volumeSlider, 0, 0);
        _volumePanel.Controls.Add(_volumePercentLabel, 0, 1);
        _playbackButtonsFlow.Controls.Add(_volumePanel);
        _playbackButtonsFlow.Controls.Add(_fullscreenButton);
        _playbackButtonsFlow.Controls.Add(_subtitleButton);
        _playbackButtonsFlow.Controls.Add(_audioButton);
        _playbackButtonsFlow.Controls.Add(_castButton);
        ConfigurePlaybackHoverMenus();

        var playerLayout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Margin = new Padding(0), Padding = new Padding(0) };
        playerLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        playerLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        playerLayout.Controls.Add(_progressRow, 0, 0);
        playerLayout.Controls.Add(_playbackButtonsContainer, 0, 1);
        _playerControls.Controls.Add(playerLayout);

        _videoView.Dock = DockStyle.Fill;
        _videoView.Margin = Padding.Empty;
        _videoView.Padding = Padding.Empty;
        _videoView.BackColor = Color.Black;
        _videoView.MediaPlayer = _mediaPlayer;
        _videoView.MouseDown += (_, _) => FocusPlaybackWindowForShortcuts();
        _videoSurfacePanel.MouseDown += (_, _) => FocusPlaybackWindowForShortcuts();
        _videoHost.MouseDown += (_, _) => FocusPlaybackWindowForShortcuts();
        _videoView.MouseDoubleClick += (_, e) => HandleVideoDoubleClickForFullscreen(e.Button);
        _videoSurfacePanel.MouseDoubleClick += (_, e) => HandleVideoDoubleClickForFullscreen(e.Button);
        _videoHost.MouseDoubleClick += (_, e) => HandleVideoDoubleClickForFullscreen(e.Button);

        _statusLabel.Dock = DockStyle.Bottom;
        _statusLabel.Height = 30;
        _statusLabel.BorderStyle = BorderStyle.None;
        _statusLabel.ReadOnly = true;
        _statusLabel.Multiline = false;
        _statusLabel.WordWrap = false;
        _statusLabel.ScrollBars = RichTextBoxScrollBars.None;
        _statusLabel.RightToLeft = RightToLeft.No;
        _statusLabel.TabStop = false;
        _statusLabel.Cursor = Cursors.Default;
        _statusLabel.ShortcutsEnabled = false;
        _statusLabel.HideSelection = true;
        _statusLabel.BackColor = GetPlayerBackdropColor();
        _statusLabel.ForeColor = _darkMode ? Color.White : SystemColors.ControlText;
        _statusLabel.Text = "Tilføj en streamingtjeneste for at starte";
        _statusLabel.TextChanged += (_, _) => HandleStatusLabelTextChanged();
        _statusLabel.SelectionChanged += (_, _) => ClearStatusLabelSelection();
        _statusLabel.MouseDown += (_, _) => BeginInvokeIfReady(ClearStatusLabelSelection);

        _downloadProgressBar.Dock = DockStyle.Fill;
        _downloadProgressBar.Style = ProgressBarStyle.Continuous;
        _downloadProgressBar.Minimum = 0;
        _downloadProgressBar.Maximum = 100;
        _downloadProgressBar.Value = 0;

        _downloadProgressLabel.Dock = DockStyle.Fill;
        _downloadProgressLabel.TextAlign = ContentAlignment.MiddleRight;
        _downloadProgressLabel.Text = "0%";
        _downloadProgressLabel.MinimumSize = new Size(58, 0);
        _downloadProgressLabel.Font = new Font(Font.FontFamily, 8.5f);

        _cancelDownloadButton.Text = "Annuller";
        _cancelDownloadButton.AutoSize = true;
        _cancelDownloadButton.Font = new Font(Font.FontFamily, 8.5f);
        _cancelDownloadButton.Enabled = false;
        _cancelDownloadButton.Click += (_, _) => _downloadCancellationTokenSource?.Cancel();

        _downloadProgressRow.Dock = DockStyle.Bottom;
        _downloadProgressRow.Height = 22;
        _downloadProgressRow.ColumnCount = 4;
        _downloadProgressRow.Padding = new Padding(8, 1, 8, 1);
        _downloadProgressRow.ColumnStyles.Clear();
        _downloadProgressRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _downloadProgressRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, DownloadProgressBarWidth));
        _downloadProgressRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 58));
        _downloadProgressRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _downloadProgressRow.Visible = false;
        _downloadProgressRow.Controls.Add(_downloadProgressBar, 1, 0);
        _downloadProgressRow.Controls.Add(_downloadProgressLabel, 2, 0);
        _downloadProgressRow.Controls.Add(_cancelDownloadButton, 3, 0);

        _mediaPlayer.Playing += (_, _) => BeginInvokeIfReady(async () =>
        {
            if (IsPlaybackCallbackSuppressed())
            {
                return;
            }

            _playbackTimer.Start();
            await RefreshPlayerTracksAsync();
            if (IsPlaybackCallbackSuppressed())
            {
                return;
            }

            UpdateRecordingUi();
            UpdatePlaybackControlVisibility();
            RestorePlaybackStatus();
            UpdatePlayPauseButtonText();
        });
        _mediaPlayer.Paused += (_, _) => BeginInvokeIfReady(() =>
        {
            if (IsPlaybackCallbackSuppressed())
            {
                return;
            }

            UpdatePlayPauseButtonText();
            EnsurePlaybackControlsVisible();
        });
        _mediaPlayer.Stopped += (_, _) => BeginInvokeIfReady(HandleUnexpectedPlaybackStopOrEnd);
        _mediaPlayer.EndReached += (_, _) => BeginInvokeIfReady(() =>
        {
            if (IsPlaybackCallbackSuppressed())
            {
                return;
            }

            MarkCurrentEpisodeWatched();
            if (!TryAutoPlayNextFavoriteEpisode())
            {
                HandleUnexpectedPlaybackStopOrEnd();
            }
        });
        _playbackTimer.Interval = 500;
        _playbackTimer.Tick += (_, _) => UpdatePlaybackProgress();
        _fullscreenControlsHideTimer.Interval = FullscreenControlsAutoHideMilliseconds;
        _fullscreenControlsHideTimer.Tick += (_, _) => HideFullscreenControlsAfterInactivity();
        _fullscreenPointerPollTimer.Interval = 200;
        _fullscreenPointerPollTimer.Tick += (_, _) => DetectFullscreenPointerMovement();
        _playbackPointerPollTimer.Interval = 50;
        _playbackPointerPollTimer.Tick += (_, _) => DetectPlaybackMouseClicks();
        _playbackPointerPollTimer.Start();
        _playbackSingleClickTimer.Interval = SystemInformation.DoubleClickTime;
        _playbackSingleClickTimer.Tick += (_, _) => HandlePlaybackSingleClickTimerTick();

        _screenImageBox.Dock = DockStyle.Fill;
        _screenImageBox.BackColor = Color.Black;
        _screenImageBox.SizeMode = PictureBoxSizeMode.Zoom;
        _screenImageBox.Visible = false;
        _screenImageBox.MouseDown += (_, _) => FocusPlaybackWindowForShortcuts();
        _screenImageBox.MouseDoubleClick += (_, e) => HandleVideoDoubleClickForFullscreen(e.Button);

        _castImageBox.Dock = DockStyle.Fill;
        _castImageBox.BackColor = Color.Black;
        _castImageBox.SizeMode = PictureBoxSizeMode.Zoom;
        _castImageBox.Visible = false;
        _castImageBox.MouseDown += (_, _) => FocusPlaybackWindowForShortcuts();
        _castImageBox.MouseDoubleClick += (_, e) => HandleVideoDoubleClickForFullscreen(e.Button);

        _sportsBrowserPanel.Dock = DockStyle.Fill;
        _sportsBrowserPanel.Visible = false;
        _sportsBrowserPanel.BackColor = Color.Black;
        _sportsBrowser.Dock = DockStyle.Fill;
        _sportsBrowser.AllowExternalDrop = false;
        _sportsBrowser.NavigationStarting += HandleSportsBrowserNavigationStarting;
        _sportsBrowser.NavigationCompleted += async (_, _) => await CompactSportsBrowserPageAsync();
        _sportsBrowser.CoreWebView2InitializationCompleted += (_, e) =>
        {
            if (!e.IsSuccess || _sportsBrowser.CoreWebView2 is null)
            {
                return;
            }

            _sportsBrowser.CoreWebView2.NewWindowRequested += HandleSportsBrowserNewWindowRequested;
            _sportsBrowser.CoreWebView2.Settings.AreBrowserAcceleratorKeysEnabled = false;
            _sportsBrowser.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
            _sportsBrowser.CoreWebView2.Settings.AreDevToolsEnabled = false;
        };
        _sportsBrowserCloseButton.Text = "Luk";
        _sportsBrowserCloseButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _sportsBrowserCloseButton.Width = 72;
        _sportsBrowserCloseButton.Height = 30;
        _sportsBrowserCloseButton.BackColor = Color.Red;
        _sportsBrowserCloseButton.ForeColor = Color.White;
        _sportsBrowserCloseButton.FlatStyle = FlatStyle.Flat;
        _sportsBrowserCloseButton.FlatAppearance.BorderColor = Color.DarkRed;
        PositionSportsBrowserCloseButton();
        _sportsBrowserCloseButton.Click += (_, _) => CloseSportsStreamBrowser();
        _sportsBrowserPanel.Resize += (_, _) => PositionSportsBrowserCloseButton();
        _sportsBrowserPanel.Controls.Add(_sportsBrowser);
        _sportsBrowserPanel.Controls.Add(_sportsBrowserCloseButton);
        _sportsBrowserCloseButton.BringToFront();

        _localPictureViewer.Dock = DockStyle.Fill;
        _localPictureViewer.SizeMode = PictureBoxSizeMode.Zoom;
        _localPictureViewer.BackColor = Color.Black;
        _localPictureViewer.Visible = false;
        _localPictureViewer.MouseDoubleClick += (_, e) => { if (e.Button == MouseButtons.Left) ToggleLocalPictureFullscreen(); };
        _localPictureFullscreenControlsHideTimer.Interval = 1800;
        _localPictureSlideshowTimer.Interval = 5000;
        _localPictureSlideshowTimer.Tick += (_, _) => AdvanceLocalPictureSlideshow();
        _videoSurfacePanel.Controls.Add(_videoView);
        _videoSurfacePanel.Controls.Add(_localPictureViewer);
        _videoSurfacePanel.Controls.Add(_screenImageBox);
        _videoSurfacePanel.Controls.Add(_castImageBox);
        _videoSurfacePanel.Controls.Add(_sportsBrowserPanel);
        _videoHost.Controls.Add(_videoSurfacePanel);
        _videoHost.Controls.Add(_playerControls);
        _videoHost.Controls.Add(_downloadProgressRow);
        _videoHost.Controls.Add(_statusLabel);
        _videoSurfacePanel.SendToBack();
        _playerControls.BringToFront();
        _downloadProgressRow.BringToFront();
        _statusLabel.BringToFront();
        UpdateNormalVideoSurfaceBounds();
        RegisterFullscreenActivityHandlers(_videoHost);
        _fullscreenShortcutMessageFilter = new FullscreenShortcutMessageFilter(
            HandlePlaybackShortcut,
            HandleFullscreenPointerActivity,
            HandleGlobalPlaybackDoubleClick,
            IsCursorOverVideoSurface);
        Application.AddMessageFilter(_fullscreenShortcutMessageFilter);
        RecenterPlaybackButtons();

        SetupRendererDiscovery();
    }

    private TabPage CreateChannelsTab()
    {
        var page = new TabPage("Kanaler") { Padding = Padding.Empty };
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 1, ColumnCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _channelsBackButton.Text = string.Empty;
        _channelsBackButton.AutoSize = false;
        _channelsBackButton.Size = new Size(44, 36);
        _channelsBackButton.Dock = DockStyle.Fill;
        ApplyPlaybackButtonImage(_channelsBackButton, BackButtonImageFileName, L("Tilbage", "Back"));
        ConfigureHeaderNavigationButton(_channelsBackButton);
        _channelsBackButton.TextAlign = ContentAlignment.MiddleCenter;
        SetBackButtonAvailable(_channelsBackButton, false);
        _channelsBackButton.Click += (_, _) => NavigateChannelsBack();
        var header = BuildPagedHeader(_channelsPrevPageButton, _channelsNextPageButton, _channelsPageLabel);
        _channelsPrevPageButton.Click += (_, _) => ChangePage("Kanaler", -1);
        _channelsNextPageButton.Click += (_, _) => ChangePage("Kanaler", 1);
        if (header is TableLayoutPanel channelsHeader)
        {
            channelsHeader.Controls.Add(_channelsBackButton, 0, 0);
            SetBackButtonAvailable(_channelsBackButton, false);
        }
        root.Controls.Add(CreateCleanListFrame(_channelsList, header), 0, 0);
        page.Controls.Add(root);
        return page;
    }

    private TabPage CreateMoviesTab()
    {
        var page = new TabPage("Film") { Padding = Padding.Empty };
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 1, ColumnCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var header = BuildPagedHeader(_moviesPrevPageButton, _moviesNextPageButton, _moviesPageLabel);
        _moviesPrevPageButton.Click += (_, _) => ChangePage("Film", -1);
        _moviesNextPageButton.Click += (_, _) => ChangePage("Film", 1);
        root.Controls.Add(CreateCleanListFrame(_moviesList, header), 0, 0);
        page.Controls.Add(root);
        return page;
    }

    private void ApplyTabVisibility()
    {
        var selectedTabText = _tabs.SelectedTab?.Text;

        ApplySingleTabVisibility(_channelsTabPage, _showChannelsTab, 0);
        ApplySingleTabVisibility(_moviesTabPage, _showMoviesTab, Math.Min(1, _tabs.TabPages.Count));
        ApplySingleTabVisibility(_seriesTabPage, _showSeriesTab, Math.Min(2, _tabs.TabPages.Count));
        ApplySingleTabVisibility(_localVideosTabPage, _localVideosEnabled, Math.Min(3, _tabs.TabPages.Count));

        if (_favoritesTabPage is not null)
        {
            if (_tabs.TabPages.Contains(_favoritesTabPage))
            {
                if (_tabs.TabPages.IndexOf(_favoritesTabPage) != _tabs.TabPages.Count - 1)
                {
                    _tabs.TabPages.Remove(_favoritesTabPage);
                    _tabs.TabPages.Add(_favoritesTabPage);
                }
            }
            else
            {
                _tabs.TabPages.Add(_favoritesTabPage);
            }
        }

        var selectedTab = _tabs.TabPages.Cast<TabPage>().FirstOrDefault(tab => tab.Text == selectedTabText);
        if (selectedTab is not null)
        {
            _tabs.SelectedTab = selectedTab;
        }

        UpdateTabButtonStates();
    }

    private void ApplySingleTabVisibility(TabPage? tabPage, bool visible, int insertIndex)
    {
        if (tabPage is null)
        {
            return;
        }

        if (visible)
        {
            if (!_tabs.TabPages.Contains(tabPage))
            {
                _tabs.TabPages.Insert(Math.Min(insertIndex, _tabs.TabPages.Count), tabPage);
            }
        }
        else if (_tabs.TabPages.Contains(tabPage))
        {
            _tabs.TabPages.Remove(tabPage);
        }
    }


    private TabPage CreateLocalVideosTab()
    {
        var page = new TabPage("Lokale videoer") { Padding = Padding.Empty };
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 1, ColumnCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _localVideosBackButton.Text = string.Empty;
        _localVideosBackButton.AutoSize = false;
        _localVideosBackButton.Dock = DockStyle.Fill;
        ApplyPlaybackButtonImage(_localVideosBackButton, BackButtonImageFileName, L("Tilbage", "Back"));
        ConfigureHeaderNavigationButton(_localVideosBackButton);
        SetBackButtonAvailable(_localVideosBackButton, false);
        _localVideosBackButton.Click += (_, _) => NavigateLocalVideosBack();

        var header = BuildBackHeader(_localVideosBackButton, useListSurfaceBackColor: true);
        StyleLocalVideosBackHeader(header, _localVideosBackButton);
        _localVideosList.Dock = DockStyle.Fill;
        _localVideosList.Font = new Font(Font.FontFamily, 10);
        ConfigureCleanListBox(_localVideosList);
        _localVideosList.DoubleClick += (_, _) => HandleLocalVideosListAction();
        AttachEnterKeyAction(_localVideosList, () =>
        {
            HandleLocalVideosListAction();
            return Task.CompletedTask;
        });
        root.Controls.Add(CreateCleanListFrame(_localVideosList, header), 0, 0);
        page.Controls.Add(root);
        RefreshLocalVideosList();
        return page;
    }

    private void ToggleLocalVideosFromMenu()
    {
        if (_suppressLocalVideosToggle)
        {
            return;
        }

        if (_localVideosEnableButton.Checked)
        {
            if (string.IsNullOrWhiteSpace(_localVideosFolderPath) || !Directory.Exists(_localVideosFolderPath))
            {
                if (!ChooseLocalVideosFolder())
                {
                    _suppressLocalVideosToggle = true;
                    _localVideosEnableButton.Checked = false;
                    _suppressLocalVideosToggle = false;
                    return;
                }
            }

            _localVideosEnabled = true;
        }
        else
        {
            _localVideosEnabled = false;
        }

        ApplyLocalVideosStateChanged();
    }

    private void ChooseLocalVideosFolderFromMenu()
    {
        if (!ChooseLocalVideosFolder())
        {
            return;
        }

        _localVideosEnabled = true;
        _suppressLocalVideosToggle = true;
        _localVideosEnableButton.Checked = true;
        _suppressLocalVideosToggle = false;
        ApplyLocalVideosStateChanged();
    }

    private bool ChooseLocalVideosFolder()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = L("Vælg mappe med lokale videoer", "Choose folder with local videos"),
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false
        };

        if (!string.IsNullOrWhiteSpace(_localVideosFolderPath) && Directory.Exists(_localVideosFolderPath))
        {
            dialog.SelectedPath = _localVideosFolderPath;
        }

        if (dialog.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.SelectedPath))
        {
            return false;
        }

        _localVideosFolderPath = dialog.SelectedPath;
        _activeLocalVideosFolderPath = _localVideosFolderPath;
        return true;
    }

    private void ApplyLocalVideosStateChanged()
    {
        RefreshLocalVideosList();
        if (!_localVideosEnabled && string.Equals(_startupTab, "Lokale videoer", StringComparison.Ordinal))
        {
            _startupTab = "Favoritter";
        }

        UpdateStartupTabChecks();
        ApplyTabVisibility();
        UpdateTabButtonStates();
        SaveState();
    }

    private void ResetLocalVideosToRoot()
    {
        if (!_localVideosEnabled || string.IsNullOrWhiteSpace(_localVideosFolderPath) || !Directory.Exists(_localVideosFolderPath))
        {
            return;
        }

        PopulateLocalVideosList(_localVideosFolderPath);
    }

    private void RefreshLocalVideosBrowser(string term)
    {
        if (string.IsNullOrWhiteSpace(term))
        {
            RefreshLocalVideosList();
            return;
        }

        if (!_localVideosEnabled || string.IsNullOrWhiteSpace(_localVideosFolderPath) || !Directory.Exists(_localVideosFolderPath))
        {
            _activeLocalVideosFolderPath = null;
            _localVideosList.Items.Clear();
            SetBackButtonAvailable(_localVideosBackButton, false);
            return;
        }

        _activeLocalVideosFolderPath = _localVideosFolderPath;
        _localVideosList.BeginUpdate();
        try
        {
            _localVideosList.Items.Clear();
            foreach (var file in EnumerateLocalVideoFilesRecursive(_localVideosFolderPath)
                .Where(path => Path.GetFileNameWithoutExtension(path).Contains(term, StringComparison.OrdinalIgnoreCase))
                .OrderBy(path => Path.GetRelativePath(_localVideosFolderPath, path), StringComparer.CurrentCultureIgnoreCase))
            {
                var relativeName = Path.ChangeExtension(Path.GetRelativePath(_localVideosFolderPath, file), null);
                _localVideosList.Items.Add(new LocalVideoBrowserItem(file, relativeName, IsDirectory: false));
            }
        }
        finally
        {
            _localVideosList.EndUpdate();
        }

        SetBackButtonAvailable(_localVideosBackButton, false);
    }

    private static IEnumerable<string> EnumerateLocalVideoFilesRecursive(string rootPath)
    {
        var pending = new Stack<string>();
        pending.Push(rootPath);

        while (pending.Count > 0)
        {
            var current = pending.Pop();
            IEnumerable<string> directories;
            IEnumerable<string> files;

            try
            {
                directories = Directory.EnumerateDirectories(current).ToList();
                files = Directory.EnumerateFiles(current).ToList();
            }
            catch (UnauthorizedAccessException)
            {
                continue;
            }
            catch (IOException)
            {
                continue;
            }

            foreach (var directory in directories)
            {
                pending.Push(directory);
            }

            foreach (var file in files.Where(IsLocalVideoFile))
            {
                yield return file;
            }
        }
    }

    private void RefreshLocalVideosList()
    {
        if (!_localVideosEnabled || string.IsNullOrWhiteSpace(_localVideosFolderPath) || !Directory.Exists(_localVideosFolderPath))
        {
            _activeLocalVideosFolderPath = null;
            _localVideosList.Items.Clear();
            SetBackButtonAvailable(_localVideosBackButton, false);
            return;
        }

        var targetFolder = !string.IsNullOrWhiteSpace(_activeLocalVideosFolderPath) && Directory.Exists(_activeLocalVideosFolderPath)
            ? _activeLocalVideosFolderPath
            : _localVideosFolderPath;
        PopulateLocalVideosList(targetFolder);
    }

    private void PopulateLocalVideosList(string directoryPath)
    {
        _activeLocalVideosFolderPath = directoryPath;
        _localVideosList.BeginUpdate();
        try
        {
            _localVideosList.Items.Clear();
            foreach (var directory in Directory.EnumerateDirectories(directoryPath).OrderBy(path => Path.GetFileName(path), StringComparer.CurrentCultureIgnoreCase))
            {
                _localVideosList.Items.Add(new LocalVideoBrowserItem(directory, Path.GetFileName(directory), IsDirectory: true));
            }

            foreach (var file in Directory.EnumerateFiles(directoryPath).Where(IsLocalVideoFile).OrderBy(path => Path.GetFileName(path), StringComparer.CurrentCultureIgnoreCase))
            {
                _localVideosList.Items.Add(new LocalVideoBrowserItem(file, Path.GetFileNameWithoutExtension(file), IsDirectory: false));
            }
        }
        catch (UnauthorizedAccessException)
        {
            _localVideosList.Items.Add(new LocalVideoBrowserItem(directoryPath, L("Ingen adgang", "Access denied"), IsDirectory: false, IsMessage: true));
        }
        catch (IOException)
        {
            _localVideosList.Items.Add(new LocalVideoBrowserItem(directoryPath, L("Kan ikke læse mappen", "Cannot read folder"), IsDirectory: false, IsMessage: true));
        }
        finally
        {
            _localVideosList.EndUpdate();
        }

        SetBackButtonAvailable(_localVideosBackButton, !string.Equals(
            Path.GetFullPath(directoryPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
            Path.GetFullPath(_localVideosFolderPath ?? directoryPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
            StringComparison.OrdinalIgnoreCase));
    }

    private void NavigateLocalVideosBack()
    {
        if (string.IsNullOrWhiteSpace(_activeLocalVideosFolderPath) || string.IsNullOrWhiteSpace(_localVideosFolderPath))
        {
            return;
        }

        var root = Path.GetFullPath(_localVideosFolderPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var current = Path.GetFullPath(_activeLocalVideosFolderPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (string.Equals(root, current, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var parent = Directory.GetParent(current)?.FullName;
        PopulateLocalVideosList(string.IsNullOrWhiteSpace(parent) || !parent.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? root : parent);
    }

    private void HandleLocalVideosListAction()
    {
        if (_localVideosList.SelectedItem is not LocalVideoBrowserItem selected || selected.IsMessage)
        {
            return;
        }

        if (selected.IsDirectory)
        {
            PopulateLocalVideosList(selected.Path);
            return;
        }

        _ = PlayItemAsync(new PlaylistItem(selected.DisplayName, new Uri(selected.Path).AbsoluteUri, PlaylistItemType.Movie, SourceKey: "local-videos"));
    }

    private static bool IsLocalVideoFile(string filePath)
    {
        return Path.GetExtension(filePath).ToLowerInvariant() is ".mp4" or ".mkv" or ".avi" or ".mov" or ".wmv" or ".m4v" or ".ts" or ".webm" or ".mpg" or ".mpeg";
    }



    private void ConfigureIconOnlyBackButton(Button button)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.UseVisualStyleBackColor = false;
        button.BackColor = button.Parent?.BackColor ?? (_darkMode ? DarkSurface : SystemColors.Control);
        button.FlatAppearance.BorderColor = button.BackColor;
        button.FlatAppearance.MouseOverBackColor = button.BackColor;
        button.FlatAppearance.MouseDownBackColor = button.BackColor;
        button.Cursor = Cursors.Hand;
        button.Padding = Padding.Empty;
        button.Text = string.Empty;
        button.MinimumSize = Size.Empty;
        button.MaximumSize = Size.Empty;
        button.ImageAlign = ContentAlignment.MiddleCenter;
    }

    private void ConfigureBorderlessHeaderIconButton(Button button)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.UseVisualStyleBackColor = false;
        button.BackColor = button.Parent?.BackColor ?? (_darkMode ? DarkSurface : SystemColors.Control);
        button.FlatAppearance.BorderColor = button.BackColor;
        button.FlatAppearance.MouseOverBackColor = button.BackColor;
        button.FlatAppearance.MouseDownBackColor = button.BackColor;
        button.Cursor = Cursors.Hand;
        button.Padding = Padding.Empty;
        button.Margin = Padding.Empty;
        button.Text = string.Empty;
        button.ImageAlign = ContentAlignment.MiddleCenter;
        button.TextImageRelation = TextImageRelation.Overlay;
        button.TabStop = false;
    }

    private void ConfigureHeaderNavigationButton(Button button)
    {
        if (_simpleMode && IsPageNavigationButton(button))
        {
            button.Visible = false;
            button.Size = Size.Empty;
            return;
        }

        ConfigurePlaybackControlButton(button);
        button.Text = string.Empty;
        button.AutoSize = false;
        button.Dock = DockStyle.Fill;
        button.Margin = new Padding(0, 4, 0, 4);
        button.MinimumSize = Size.Empty;
        button.MaximumSize = Size.Empty;
        button.UseVisualStyleBackColor = false;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        var headerBackColor = _darkMode ? DarkSurface : SystemColors.Control;
        button.BackColor = headerBackColor;
        button.FlatAppearance.BorderColor = button.BackColor;
        button.FlatAppearance.MouseOverBackColor = button.BackColor;
        button.FlatAppearance.MouseDownBackColor = button.BackColor;
        button.ImageAlign = ContentAlignment.MiddleCenter;
        button.TextImageRelation = TextImageRelation.Overlay;
    }

    private bool IsPagedHeaderButton(Button button) =>
        ReferenceEquals(button, _channelsBackButton)
        || ReferenceEquals(button, _seriesBackButton)
        || ReferenceEquals(button, _localVideosBackButton)
        || ReferenceEquals(button, _favoritesSeriesBackButton)
        || ReferenceEquals(button, _channelsPrevPageButton)
        || ReferenceEquals(button, _channelsNextPageButton)
        || ReferenceEquals(button, _moviesPrevPageButton)
        || ReferenceEquals(button, _moviesNextPageButton)
        || ReferenceEquals(button, _seriesPrevPageButton)
        || ReferenceEquals(button, _seriesNextPageButton)
        || ReferenceEquals(button, _favoritesPrevPageButton)
        || ReferenceEquals(button, _favoritesNextPageButton);

    private bool IsPageNavigationButton(Button button) =>
        ReferenceEquals(button, _channelsPrevPageButton)
        || ReferenceEquals(button, _channelsNextPageButton)
        || ReferenceEquals(button, _moviesPrevPageButton)
        || ReferenceEquals(button, _moviesNextPageButton)
        || ReferenceEquals(button, _seriesPrevPageButton)
        || ReferenceEquals(button, _seriesNextPageButton)
        || ReferenceEquals(button, _favoritesPrevPageButton)
        || ReferenceEquals(button, _favoritesNextPageButton);

    private TabPage CreateLocalPicturesTab()
    {
        var page = new TabPage("Lokale billeder") { Padding = Padding.Empty };
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 1, ColumnCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _localPicturesBackButton.Text = string.Empty;
        _localPicturesBackButton.AutoSize = false;
        _localPicturesBackButton.Size = new Size(44, 36);
        ApplyPlaybackButtonImage(_localPicturesBackButton, BackButtonImageFileName, L("Tilbage", "Back"));
        ConfigureIconOnlyBackButton(_localPicturesBackButton);
        _localPicturesBackButton.Location = new Point(0, 8);
        _localPicturesBackButton.Anchor = AnchorStyles.Left | AnchorStyles.Top;
        _localPicturesBackButton.TextAlign = ContentAlignment.MiddleCenter;
        _localPicturesBackButton.Visible = false;
        _localPicturesBackButton.Click += (_, _) => NavigateLocalPicturesBack();

        var header = new Panel { Dock = DockStyle.Fill, Padding = Padding.Empty, Visible = false };
        _localPicturesBackButton.Dock = DockStyle.Fill;
        header.Controls.Add(_localPicturesBackButton);
        header.Visible = _localPicturesBackButton.Visible;
        _localPicturesBackButton.VisibleChanged += (_, _) => header.Visible = _localPicturesBackButton.Visible;
        _localPicturesList.Dock = DockStyle.Fill;
        _localPicturesList.Font = new Font(Font.FontFamily, 10);
        ConfigureCleanListBox(_localPicturesList);
        ApplyLocalPicturesListTheme();
        _localPicturesList.DoubleClick += (_, _) => HandleLocalPicturesListAction();
        AttachEnterKeyAction(_localPicturesList, () =>
        {
            HandleLocalPicturesListAction();
            return Task.CompletedTask;
        });
        root.Controls.Add(CreateCleanListFrame(_localPicturesList, header), 0, 0);
        page.Controls.Add(root);
        RefreshLocalPicturesList();
        return page;
    }

    private void ToggleLocalPicturesFromMenu()
    {
        if (_suppressLocalPicturesToggle)
        {
            return;
        }

        if (_localPicturesEnableButton.Checked)
        {
            if (string.IsNullOrWhiteSpace(_localPicturesFolderPath) || !Directory.Exists(_localPicturesFolderPath))
            {
                if (!ChooseLocalPicturesFolder())
                {
                    _suppressLocalPicturesToggle = true;
                    _localPicturesEnableButton.Checked = false;
                    _suppressLocalPicturesToggle = false;
                    return;
                }
            }

            _localPicturesEnabled = true;
        }
        else
        {
            _localPicturesEnabled = false;
            HideLocalPictureViewer();
        }

        ApplyLocalPicturesStateChanged();
    }

    private void ChooseLocalPicturesFolderFromMenu()
    {
        if (!ChooseLocalPicturesFolder())
        {
            return;
        }

        _localPicturesEnabled = true;
        _suppressLocalPicturesToggle = true;
        _localPicturesEnableButton.Checked = true;
        _suppressLocalPicturesToggle = false;
        ApplyLocalPicturesStateChanged();
    }

    private bool ChooseLocalPicturesFolder()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = L("Vælg mappe med lokale billeder", "Choose folder with local pictures"),
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false
        };

        if (!string.IsNullOrWhiteSpace(_localPicturesFolderPath) && Directory.Exists(_localPicturesFolderPath))
        {
            dialog.SelectedPath = _localPicturesFolderPath;
        }

        if (dialog.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.SelectedPath))
        {
            return false;
        }

        _localPicturesFolderPath = dialog.SelectedPath;
        _activeLocalPicturesFolderPath = _localPicturesFolderPath;
        return true;
    }

    private void ApplyLocalPicturesStateChanged()
    {
        RefreshLocalPicturesList();
        ApplyLocalPicturesListTheme();
        if (_localPicturesTabPage is not null)
        {
            ApplyThemeRecursive(_localPicturesTabPage, _darkMode ? DarkSurface : SystemColors.Control, _darkMode ? DarkText : SystemColors.ControlText);
        }

        ApplyTabVisibility();
        UpdateTabButtonStates();
        SaveState();
    }

    private void ApplyLocalPicturesListTheme()
    {
        _localPicturesList.BackColor = _darkMode ? DarkSurface : SystemColors.Control;
        _localPicturesList.ForeColor = _darkMode ? DarkText : SystemColors.ControlText;
        _localPicturesList.DrawMode = DrawMode.OwnerDrawFixed;
        _localPicturesList.Invalidate();
    }

    private void RefreshLocalPicturesList()
    {
        if (!_localPicturesEnabled || string.IsNullOrWhiteSpace(_localPicturesFolderPath) || !Directory.Exists(_localPicturesFolderPath))
        {
            _activeLocalPicturesFolderPath = null;
            _localPicturesList.Items.Clear();
            _localPicturesBackButton.Visible = false;
            return;
        }

        var targetFolder = !string.IsNullOrWhiteSpace(_activeLocalPicturesFolderPath) && Directory.Exists(_activeLocalPicturesFolderPath)
            ? _activeLocalPicturesFolderPath
            : _localPicturesFolderPath;
        PopulateLocalPicturesList(targetFolder);
    }

    private void PopulateLocalPicturesList(string directoryPath)
    {
        _activeLocalPicturesFolderPath = directoryPath;
        _localPicturesList.BeginUpdate();
        try
        {
            _localPicturesList.Items.Clear();
            foreach (var directory in Directory.EnumerateDirectories(directoryPath).OrderBy(path => Path.GetFileName(path), StringComparer.CurrentCultureIgnoreCase))
            {
                _localPicturesList.Items.Add(new LocalMediaBrowserItem(directory, Path.GetFileName(directory), IsDirectory: true));
            }

            foreach (var file in Directory.EnumerateFiles(directoryPath).Where(IsLocalPictureFile).OrderBy(path => Path.GetFileName(path), StringComparer.CurrentCultureIgnoreCase))
            {
                _localPicturesList.Items.Add(new LocalMediaBrowserItem(file, Path.GetFileNameWithoutExtension(file), IsDirectory: false));
            }
        }
        catch (UnauthorizedAccessException)
        {
            _localPicturesList.Items.Add(new LocalMediaBrowserItem(directoryPath, L("Ingen adgang", "Access denied"), IsDirectory: false, IsMessage: true));
        }
        catch (IOException)
        {
            _localPicturesList.Items.Add(new LocalMediaBrowserItem(directoryPath, L("Kan ikke læse mappen", "Cannot read folder"), IsDirectory: false, IsMessage: true));
        }
        finally
        {
            _localPicturesList.EndUpdate();
        }

        _localPicturesBackButton.Visible = !string.Equals(Path.GetFullPath(directoryPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
            Path.GetFullPath(_localPicturesFolderPath ?? directoryPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
            StringComparison.OrdinalIgnoreCase);
    }

    private void NavigateLocalPicturesBack()
    {
        if (string.IsNullOrWhiteSpace(_activeLocalPicturesFolderPath) || string.IsNullOrWhiteSpace(_localPicturesFolderPath))
        {
            return;
        }

        var root = Path.GetFullPath(_localPicturesFolderPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var current = Path.GetFullPath(_activeLocalPicturesFolderPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (string.Equals(root, current, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var parent = Directory.GetParent(current)?.FullName;
        PopulateLocalPicturesList(string.IsNullOrWhiteSpace(parent) || !parent.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? root : parent);
    }

    private void HandleLocalPicturesListAction()
    {
        if (_localPicturesList.SelectedItem is not LocalMediaBrowserItem selected || selected.IsMessage)
        {
            return;
        }

        if (selected.IsDirectory)
        {
            PopulateLocalPicturesList(selected.Path);
            return;
        }

        ShowLocalPicture(selected.Path);
    }

    private void ShowLocalPicture(string picturePath, bool preserveFullscreenControls = false)
    {
        if (!File.Exists(picturePath))
        {
            return;
        }

        try
        {
            using var image = Image.FromFile(picturePath);
            var copy = new Bitmap(image);
            var oldImage = _localPictureViewer.Image;
            _localPictureViewer.Image = copy;
            if (_localPictureFullscreenBox is not null)
            {
                _localPictureFullscreenBox.Image = copy;
            }
            oldImage?.Dispose();
            _currentLocalPicturePath = picturePath;
            _currentLocalPictureFiles = !string.IsNullOrWhiteSpace(_activeLocalPicturesFolderPath) && Directory.Exists(_activeLocalPicturesFolderPath)
                ? Directory.EnumerateFiles(_activeLocalPicturesFolderPath).Where(IsLocalPictureFile).OrderBy(path => Path.GetFileName(path), StringComparer.CurrentCultureIgnoreCase).ToList()
                : [picturePath];
            if (_currentPlayingItem is not null || (_mediaPlayer.IsPlaying && string.IsNullOrWhiteSpace(_activeRendererName)))
            {
                StopVideoStreamingForLocalPictureDisplay();
            }

            _localPictureViewer.Visible = true;
            if (!preserveFullscreenControls || _fullscreenForm is null)
            {
                _localPictureViewer.BringToFront();
            }
            if (!preserveFullscreenControls || _fullscreenForm is null)
            {
                _playerControls.Visible = true;
            }
            _localPicturePreviousButton.Visible = true;
            _localPictureNextButton.Visible = true;
            _fullscreenButton.Visible = true;
            _castButton.Visible = true;
            ApplyPlaybackButtonImage(_castButton, CastButtonImageFileName, L("Cast", "Cast"));
            ApplyPlaybackButtonImage(_fullscreenButton, FullscreenButtonImageFileName, L("Fuld skærm", "Fullscreen"));
            UpdateLocalPictureNavigationButtons();
            _playbackWindowHasShortcutFocus = true;
            if (!preserveFullscreenControls)
            {
                ApplyLocalPictureControlMode();
                RecenterPlaybackButtons();
            }
            CastCurrentLocalPictureIfActive();
        }
        catch (Exception ex)
        {
            ShowAppMessage(this, $"{L("Billedet kunne ikke åbnes", "The picture could not be opened")}: {ex.Message}", L("Lokale billeder", "Local pictures"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void HideLocalPictureViewer()
    {
        if (_fullscreenForm is not null && ReferenceEquals(_fullscreenSurfaceControl, _localPictureViewer))
        {
            ExitVideoFullscreen();
        }

        _currentLocalPicturePath = null;
        _currentLocalPictureFiles.Clear();
        StopLocalPictureSlideshow();
        _localPicturePreviousButton.Visible = false;
        _localPictureNextButton.Visible = false;
        _localPictureSlideshowButton.Visible = false;
        _localPictureViewer.Visible = false;
        _localPictureViewer.Image?.Dispose();
        _localPictureViewer.Image = null;
        ApplyLocalPictureControlMode();
        ShowIdleScreenImageIfNeeded();
    }

    private void ShowAdjacentLocalPicture(int direction)
    {
        if (string.IsNullOrWhiteSpace(_currentLocalPicturePath) || _currentLocalPictureFiles.Count == 0)
        {
            return;
        }

        var index = _currentLocalPictureFiles.FindIndex(path => string.Equals(path, _currentLocalPicturePath, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            return;
        }

        var nextIndex = Math.Max(0, Math.Min(_currentLocalPictureFiles.Count - 1, index + direction));
        if (nextIndex != index)
        {
            ShowLocalPicture(_currentLocalPictureFiles[nextIndex], preserveFullscreenControls: true);
            RestartLocalPictureSlideshowTimerIfRunning();
        }
    }

    private void ToggleLocalPictureSlideshow()
    {
        if (_localPictureSlideshowActive)
        {
            StopLocalPictureSlideshow();
            return;
        }

        if (_localPictureViewer.Image is null || _currentLocalPictureFiles.Count == 0)
        {
            return;
        }

        _localPictureSlideshowActive = true;
        _localPictureSlideshowPaused = false;
        ApplyLocalPictureControlMode();
        if (_fullscreenForm is null)
        {
            ToggleVideoFullscreen();
        }

        RestartLocalPictureSlideshowTimerIfRunning();
        ShowFullscreenControlsTemporarily();
    }

    private void StopLocalPictureSlideshow(bool updateControls = true)
    {
        _localPictureSlideshowTimer.Stop();
        _localPictureSlideshowActive = false;
        _localPictureSlideshowPaused = false;
        if (updateControls)
        {
            ApplyLocalPictureControlMode();
        }
    }

    private void ToggleLocalPictureSlideshowPause()
    {
        if (!_localPictureSlideshowActive)
        {
            return;
        }

        _localPictureSlideshowPaused = !_localPictureSlideshowPaused;
        if (_localPictureSlideshowPaused)
        {
            _localPictureSlideshowTimer.Stop();
        }
        else
        {
            RestartLocalPictureSlideshowTimerIfRunning();
        }

        ApplyLocalPictureControlMode();
        ShowFullscreenControlsTemporarily();
    }

    private void RestartLocalPictureSlideshowTimerIfRunning()
    {
        if (!_localPictureSlideshowActive || _localPictureSlideshowPaused)
        {
            return;
        }

        _localPictureSlideshowTimer.Stop();
        _localPictureSlideshowTimer.Start();
    }

    private void AdvanceLocalPictureSlideshow()
    {
        if (!_localPictureSlideshowActive || _localPictureSlideshowPaused || _currentLocalPictureFiles.Count == 0)
        {
            return;
        }

        var index = string.IsNullOrWhiteSpace(_currentLocalPicturePath)
            ? -1
            : _currentLocalPictureFiles.FindIndex(path => string.Equals(path, _currentLocalPicturePath, StringComparison.OrdinalIgnoreCase));
        var nextIndex = index < 0 || index >= _currentLocalPictureFiles.Count - 1 ? 0 : index + 1;
        ShowLocalPicture(_currentLocalPictureFiles[nextIndex], preserveFullscreenControls: true);
        RestartLocalPictureSlideshowTimerIfRunning();
    }

    private void UpdateLocalPictureNavigationButtons()
    {
        var index = string.IsNullOrWhiteSpace(_currentLocalPicturePath) ? -1 : _currentLocalPictureFiles.FindIndex(path => string.Equals(path, _currentLocalPicturePath, StringComparison.OrdinalIgnoreCase));
        _localPicturePreviousButton.Enabled = index > 0;
        _localPictureNextButton.Enabled = index >= 0 && index < _currentLocalPictureFiles.Count - 1;
    }



    private void StopVideoStreamingForLocalPictureDisplay()
    {
        if (_currentPlayingItem is not null)
        {
            _lastPlayableItem = _currentPlayingItem;
        }

        SuppressLiveAutoRestart();
        _stopRequestedByUser = true;
        _mediaPlayer.Pause();
        _mediaPlayer.Stop();
        _playbackTimer.Stop();
        _currentPlayingItem = null;
        _livePlaybackBehindLiveEdge = false;
        _mutedForInstantPause = false;
        _isSeekableContent = false;
        _progressSlider.Visible = false;
        _progressLabel.Visible = false;
        _progressRow.Visible = false;
        _progressSlider.Value = 0;
        _progressLabel.Text = "00:00 / 00:00";
        HideStartupScreenImage();
        UpdateRecordingUi();
        UpdatePlaybackControlVisibility();
        UpdatePlayPauseButtonText();
        UpdateVlcButtonState();
    }

    private Panel BuildLocalPictureFullscreenControls()
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 58,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(12, 8, 12, 8),
            BackColor = Color.FromArgb(210, 0, 0, 0)
        };

        Button CreateButton(string text, Action action)
        {
            var button = new Button
            {
                Text = text,
                Width = 112,
                Height = 38,
                Margin = new Padding(0, 0, 10, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = DarkInput,
                ForeColor = Color.White,
                UseVisualStyleBackColor = false,
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderColor = Color.White;
            button.Click += (_, _) => action();
            return button;
        }

        panel.Controls.Add(CreateButton(L("Forrige", "Previous"), () => ShowAdjacentLocalPicture(-1)));
        panel.Controls.Add(CreateButton(L("Næste", "Next"), () => ShowAdjacentLocalPicture(1)));
        panel.Controls.Add(CreateButton(L("Luk fuld skærm", "Exit fullscreen"), CloseLocalPictureFullscreen));
        return panel;
    }

    private void ToggleLocalPictureFullscreen()
    {
        ToggleVideoFullscreen();
    }

    private void CloseLocalPictureFullscreen()
    {
        if (_fullscreenForm is not null && ReferenceEquals(_fullscreenSurfaceControl, _localPictureViewer))
        {
            ExitVideoFullscreen();
        }
    }

    private static bool IsLocalPictureFile(string filePath)
    {
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(extension))
        {
            return false;
        }

        if (extension is ".jpg" or ".jpeg" or ".jpe" or ".jfif" or ".png" or ".bmp" or ".dib"
            or ".rle" or ".gif" or ".tif" or ".tiff" or ".ico" or ".webp" or ".heic"
            or ".heif" or ".wmf" or ".emf")
        {
            return true;
        }

        return ImageCodecInfo.GetImageDecoders()
            .SelectMany(codec => codec.FilenameExtension?.Split(';', StringSplitOptions.RemoveEmptyEntries) ?? Array.Empty<string>())
            .Select(pattern => pattern.Trim().TrimStart('*').ToLowerInvariant())
            .Any(patternExtension => string.Equals(patternExtension, extension, StringComparison.OrdinalIgnoreCase));
    }

    private TabPage CreateSeriesTab()
    {
        var page = new TabPage("Serier") { Padding = Padding.Empty };
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 1, ColumnCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _seriesBackButton.Text = string.Empty;
        _seriesBackButton.AutoSize = false;
        _seriesBackButton.Size = new Size(44, 36);
        _seriesBackButton.Dock = DockStyle.Fill;
        ApplyPlaybackButtonImage(_seriesBackButton, BackButtonImageFileName, L("Tilbage", "Back"));
        ConfigureHeaderNavigationButton(_seriesBackButton);
        _seriesBackButton.TextAlign = ContentAlignment.MiddleCenter;
        SetBackButtonAvailable(_seriesBackButton, false);
        _seriesBackButton.Click += (_, _) => NavigateSeriesBack();
        var header = BuildPagedHeader(_seriesPrevPageButton, _seriesNextPageButton, _seriesPageLabel);
        _seriesPrevPageButton.Click += (_, _) => ChangePage("Serier", -1);
        _seriesNextPageButton.Click += (_, _) => ChangePage("Serier", 1);
        if (header is TableLayoutPanel seriesHeader)
        {
            seriesHeader.Controls.Add(_seriesBackButton, 0, 0);
            SetBackButtonAvailable(_seriesBackButton, false);
        }
        root.Controls.Add(CreateCleanListFrame(_seriesList, header), 0, 0);
        page.Controls.Add(root);
        return page;
    }


    private Control BuildBackHeader(Button backButton, bool useListSurfaceBackColor = false)
    {
        var headerBackColor = _darkMode ? DarkSurface : SystemColors.Control;
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            Visible = true,
            BackColor = headerBackColor
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, PlaybackControlButtonMinWidth));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        header.Controls.Add(backButton, 0, 0);
        return header;
    }

    private void StyleLocalVideosBackHeader(Control header, Button backButton)
    {
        var backColor = _darkMode ? DarkSurface : SystemColors.Control;
        header.BackColor = backColor;
        backButton.BackColor = backColor;
        backButton.FlatAppearance.BorderColor = backColor;
        backButton.FlatAppearance.MouseOverBackColor = backColor;
        backButton.FlatAppearance.MouseDownBackColor = backColor;
    }

    private void SetBackButtonAvailable(Button backButton, bool canGoBack)
    {
        backButton.Enabled = canGoBack;
        backButton.Visible = canGoBack;

        if (backButton.Parent is TableLayoutPanel parent && parent.Controls.Count == 1)
        {
            parent.Visible = canGoBack;
        }
    }

    private Control BuildPagedHeader(Button prevButton, Button nextButton, Label pageLabel)
    {
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 7,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            Visible = true,
            BackColor = _darkMode ? DarkSurface : SystemColors.Control
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, PlaybackControlButtonMinWidth));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 56));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 56));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, PlaybackControlButtonMinWidth));
        header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        ApplyPlaybackButtonImage(prevButton, PreviousPictureButtonImageFileName, L("Forrige side", "Previous page"));
        ConfigureHeaderNavigationButton(prevButton);
        ApplyPlaybackButtonImage(nextButton, NextPictureButtonImageFileName, L("Næste side", "Next page"));
        ConfigureHeaderNavigationButton(nextButton);
        pageLabel.AutoSize = false;
        pageLabel.Dock = DockStyle.Fill;
        pageLabel.TextAlign = ContentAlignment.MiddleCenter;
        pageLabel.Padding = Padding.Empty;
        pageLabel.BackColor = header.BackColor;
        pageLabel.Text = L("Side 1/1", "Page 1/1");

        header.Controls.Add(prevButton, 2, 0);
        header.Controls.Add(pageLabel, 3, 0);
        header.Controls.Add(nextButton, 4, 0);
        return header;
    }

    private static void ConfigureFullWidthHeaderBackButton(Control header, Button backButton)
    {
        void UpdateBounds()
        {
            backButton.Bounds = new Rectangle(0, 0, header.ClientSize.Width, header.ClientSize.Height);
            backButton.BackColor = header.BackColor;
            backButton.FlatAppearance.BorderColor = backButton.BackColor;
            backButton.FlatAppearance.MouseOverBackColor = backButton.BackColor;
            backButton.FlatAppearance.MouseDownBackColor = backButton.BackColor;
            backButton.ImageAlign = ContentAlignment.MiddleCenter;
            backButton.BringToFront();
        }

        backButton.Dock = DockStyle.None;
        backButton.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right | AnchorStyles.Bottom;
        header.Resize += (_, _) => UpdateBounds();
        backButton.VisibleChanged += (_, _) =>
        {
            header.Visible = backButton.Visible;
            UpdateBounds();
        };
        header.Visible = backButton.Visible;
        UpdateBounds();
    }

    private Color GetListFrameBorderColor() => _darkMode ? DarkBorder : Color.Silver;

    private Color GetSearchInputBackColor() => _darkMode ? DarkInput : SystemColors.Window;

    private Panel CreateCleanListFrame(Control listControl, Control? header = null)
    {
        listControl.Dock = DockStyle.Fill;
        listControl.Margin = Padding.Empty;

        var frame = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            Padding = new Padding(1),
            Tag = CleanListFrameTag,
            BackColor = GetListFrameBorderColor()
        };

        if (header is null)
        {
            frame.Controls.Add(listControl);
            return frame;
        }

        header.Dock = DockStyle.Fill;
        header.Margin = Padding.Empty;
        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            RowCount = 2,
            ColumnCount = 1
        };
        var headerRow = new RowStyle(SizeType.Absolute, header.Visible ? 48 : 0);
        content.RowStyles.Add(headerRow);
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        header.VisibleChanged += (_, _) =>
        {
            headerRow.Height = header.Visible ? 48 : 0;
            content.PerformLayout();
        };
        content.Controls.Add(header, 0, 0);
        content.Controls.Add(listControl, 0, 1);
        frame.Controls.Add(content);
        return frame;
    }

    private void ConfigureCleanListBox(ListBox list)
    {
        EnableDoubleBuffering(list);
        list.BorderStyle = BorderStyle.None;
        list.IntegralHeight = false;
        list.Margin = Padding.Empty;
        list.HorizontalScrollbar = false;
        list.ItemHeight = Math.Max(list.ItemHeight, (int)Math.Ceiling(list.Font.GetHeight()) + 8);
        list.BackColor = _darkMode ? DarkSurface : SystemColors.Control;
        list.ForeColor = _darkMode ? DarkText : SystemColors.ControlText;
        if (!ReferenceEquals(list, _favoritesSimpleList))
        {
            list.DrawMode = DrawMode.OwnerDrawFixed;
            list.DrawItem += DrawPlaylistListItem;
        }
    }

    private Color GetListSelectionBackColor() => _darkMode ? DarkAccent : SystemColors.Highlight;

    private void DrawPlaylistListItem(object? sender, DrawItemEventArgs e)
    {
        if (sender is not ListBox list || e.Index < 0 || e.Index >= list.Items.Count)
        {
            return;
        }

        var selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        var backColor = selected ? GetListSelectionBackColor() : list.BackColor;
        using (var backBrush = new SolidBrush(backColor))
        {
            e.Graphics.FillRectangle(backBrush, e.Bounds);
        }

        var item = list.Items[e.Index];
        var playlistItem = item as PlaylistItem;
        var isPlayingChannel = IsCurrentlyPlayingChannel(playlistItem);
        using var font = isPlayingChannel ? new Font(e.Font ?? list.Font, FontStyle.Bold) : null;
        DrawPlaylistListDisplayText(
            e.Graphics,
            list,
            GetPlaylistListDisplayText(list, item),
            font ?? e.Font ?? list.Font,
            e.Bounds,
            selected);
        e.DrawFocusRectangle();
    }

    private void DrawPlaylistListDisplayText(Graphics graphics, ListBox list, string text, Font mainFont, Rectangle bounds, bool selected)
    {
        var mainColor = selected ? Color.White : (_darkMode ? DarkText : SystemColors.ControlText);
        if (!TrySplitTrailingBracketLabel(text, out var title, out var sourceLabel))
        {
            TextRenderer.DrawText(
                graphics,
                text,
                mainFont,
                bounds,
                mainColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            return;
        }

        using var sourceFont = new Font(mainFont.FontFamily, 9f, FontStyle.Regular);
        var sourceColor = selected ? Color.Gainsboro : Color.Gray;
        var flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
        var sourceSize = TextRenderer.MeasureText(graphics, sourceLabel, sourceFont, bounds.Size, flags);
        var availableTitleWidth = Math.Max(0, bounds.Width - sourceSize.Width - 4);
        var titleBounds = new Rectangle(bounds.X, bounds.Y, availableTitleWidth, bounds.Height);
        TextRenderer.DrawText(
            graphics,
            title,
            mainFont,
            titleBounds,
            mainColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

        var titleSize = TextRenderer.MeasureText(graphics, title, mainFont, titleBounds.Size, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        var sourceX = Math.Min(bounds.Right - sourceSize.Width, bounds.X + Math.Min(titleSize.Width, availableTitleWidth) + 4);
        var sourceBounds = new Rectangle(sourceX, bounds.Y, Math.Max(0, bounds.Right - sourceX), bounds.Height);
        TextRenderer.DrawText(graphics, sourceLabel, sourceFont, sourceBounds, sourceColor, flags | TextFormatFlags.EndEllipsis);
    }

    private static bool TrySplitTrailingBracketLabel(string text, out string title, out string sourceLabel)
    {
        title = text;
        sourceLabel = string.Empty;
        if (string.IsNullOrWhiteSpace(text) || !text.EndsWith("]", StringComparison.Ordinal))
        {
            return false;
        }

        var start = text.LastIndexOf(" [", StringComparison.Ordinal);
        if (start <= 0)
        {
            return false;
        }

        title = text[..start].TrimEnd();
        sourceLabel = text[start..];
        return !string.IsNullOrWhiteSpace(title) && sourceLabel.Length > 2;
    }


    private static void EnableDoubleBuffering(Control control)
    {
        try
        {
            typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(control, true, null);
        }
        catch
        {
            // Best-effort flicker reduction only.
        }
    }

    private static void ConfigureCleanGrid(DataGridView grid)
    {
        EnableDoubleBuffering(grid);
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.None;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.Margin = Padding.Empty;
        grid.AdvancedCellBorderStyle.All = DataGridViewAdvancedCellBorderStyle.None;
        grid.AdvancedColumnHeadersBorderStyle.All = DataGridViewAdvancedCellBorderStyle.None;
        grid.AdvancedRowHeadersBorderStyle.All = DataGridViewAdvancedCellBorderStyle.None;
    }

    private static int GetFixedListPanelWidth()
    {
        return (int)Math.Round(MainTabSlotWidth * MainTabSlotCount * 0.9, MidpointRounding.AwayFromZero);
    }

    private void OnTabsMouseDown(object? sender, MouseEventArgs e)
    {
        for (var i = 0; i < _tabs.TabCount; i++)
        {
            if (!_tabs.GetTabRect(i).Contains(e.Location))
            {
                continue;
            }

            var tabText = _tabs.TabPages[i].Text;
            if (tabText == "Kanaler")
            {
                ResetChannelsToRoot();
            }
            else if (tabText == "Serier")
            {
                ResetSeriesToRoot();
            }
            break;
        }
    }

    private TabPage CreateFavoritesTab()
    {
        var page = new TabPage("Favoritter") { Padding = Padding.Empty };
        _favoritesSubTabs.Dock = DockStyle.Top;
        _favoritesSubTabs.Height = 36;
        _favoritesSubTabs.DrawMode = TabDrawMode.OwnerDrawFixed;
        _favoritesSubTabs.SizeMode = TabSizeMode.Fixed;
        _favoritesSubTabs.ItemSize = new Size(GetFixedListPanelWidth() / 3, 30);
        _favoritesSubTabs.Padding = new Point(0, 0);
        _favoritesSubTabs.DrawItem += DrawFavoritesSubTabItem;
        _favoritesSubTabs.MouseUp += FavoritesSubTabsMouseUp;
        _favoritesSubTabs.TabPages.Clear();
        _favoritesSubTabs.TabPages.Add("Kanaler", "Kanaler");
        _favoritesSubTabs.TabPages.Add("Film", "Film");
        _favoritesSubTabs.TabPages.Add("Serier", "Serier");
        _favoritesSubTabs.SelectedIndexChanged += (_, _) =>
        {
            if (_suppressFavoritesSubTabChanged)
            {
                return;
            }

            _favoritesSubTab = _favoritesSubTabs.SelectedTab?.Text ?? "Kanaler";
            _favoritesPageIndex = 0;
            ResetFavoriteSeriesNavigation();
            UpdateTabButtonStates();
            ScheduleStateSave();
            ScheduleFavoritesTabRefresh();
        };
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, Padding = new Padding(6, 4, 6, 4) };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 64));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 64));

        _epgWindowLabel.Dock = DockStyle.Fill;
        _epgWindowLabel.TextAlign = ContentAlignment.MiddleLeft;
        _epgBackButton.Text = string.Empty;
        _epgBackButton.Dock = DockStyle.Fill;
        _epgBackButton.TabStop = false;
        ApplyPlaybackButtonImage(_epgBackButton, PreviousPictureButtonImageFileName, L("Tilbage", "Back"));
        ConfigureIconOnlyBackButton(_epgBackButton);
        _epgBackButton.Click += (_, _) =>
        {
            ScrollTimelineByMinutes(-30);
            _tabs.Focus();
        };
        _epgForwardButton.Text = string.Empty;
        _epgForwardButton.Dock = DockStyle.Fill;
        _epgForwardButton.TabStop = false;
        ApplyPlaybackButtonImage(_epgForwardButton, NextPictureButtonImageFileName, L("Frem", "Forward"));
        ConfigureIconOnlyBackButton(_epgForwardButton);
        _epgForwardButton.Click += (_, _) =>
        {
            ScrollTimelineByMinutes(30);
            _tabs.Focus();
        };
        header.Controls.Add(_epgWindowLabel, 0, 0);
        header.Controls.Add(_epgBackButton, 1, 0);
        header.Controls.Add(_epgForwardButton, 2, 0);

        var epgBody = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 1, ColumnCount = 2 };
        epgBody.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        epgBody.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, FavoriteTimelineMinChannelLabelWidth));
        epgBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _epgChannelsPanel.Dock = DockStyle.Fill;
        _epgChannelsPanel.AutoScroll = false;
        _epgChannelsPanel.Resize += (_, _) => ConfigureVerticalScroll();
        _epgChannelRows.FlowDirection = FlowDirection.TopDown;
        _epgChannelRows.WrapContents = false;
        _epgChannelRows.AutoSize = false;
        _epgChannelRows.Margin = new Padding(0);
        _epgChannelRows.Padding = new Padding(0);
        _epgChannelsPanel.Controls.Add(_epgChannelRows);

        _epgTimelineScroll.Dock = DockStyle.Fill;
        _epgTimelineScroll.AutoScroll = false;
        _epgTimelineScroll.Resize += (_, _) => ConfigureVerticalScroll();
        _epgTimelineScroll.Resize += (_, _) =>
        {
            if (_epgTimelineContent.Width > 0)
            {
                ConfigureTimelineScrollBar(_epgTimelineContent.Width, false);
            }
        };
        _epgTimelineScroll.Paint += (_, e) =>
        {
            // No vertical now-line; current program is highlighted in row boxes.
        };
        _epgTimelineContent.Dock = DockStyle.None;
        _epgTimelineContent.AutoSize = false;
        _epgTimelineContent.ColumnCount = 1;
        _epgTimelineContent.RowCount = 1;
        _epgTimelineContent.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _epgProgramRows.FlowDirection = FlowDirection.TopDown;
        _epgProgramRows.WrapContents = false;
        _epgProgramRows.AutoSize = false;
        _epgProgramRows.Margin = new Padding(0);
        _epgProgramRows.Padding = new Padding(0);

        _epgTimelineContent.Controls.Add(_epgProgramRows, 0, 0);
        _epgTimelineScroll.Controls.Add(_epgTimelineContent);
        _epgVerticalScroll.Dock = DockStyle.Fill;
        _epgVerticalScroll.Minimum = 0;
        _epgVerticalScroll.Visible = false;
        _epgVerticalScroll.Scroll += (_, _) => ApplyVerticalScroll();

        _epgChannelsPanel.MouseWheel += HandleFavoritesMouseWheel;
        _epgTimelineScroll.MouseWheel += HandleFavoritesMouseWheel;
        _epgChannelRows.MouseWheel += HandleFavoritesMouseWheel;
        _epgProgramRows.MouseWheel += HandleFavoritesMouseWheel;

        epgBody.Controls.Add(_epgChannelsPanel, 0, 0);
        epgBody.Controls.Add(_epgTimelineScroll, 1, 0);

        _favoritesEpgHost.Dock = DockStyle.Fill;
        _favoritesEpgHost.Controls.Clear();
        _favoritesEpgHost.Controls.Add(root);

        _favoritesSimpleHost.Dock = DockStyle.Fill;
        _favoritesSimpleList.Dock = DockStyle.Fill;
        _favoritesSimpleList.Font = new Font(Font.FontFamily, 11f);
        ConfigureCleanListBox(_favoritesSimpleList);
        _favoritesSimpleList.HorizontalScrollbar = false;
        _favoritesSimpleList.DrawMode = DrawMode.OwnerDrawFixed;
        UpdateFavoritesSimpleListItemHeight([]);
        _favoritesSimpleList.DrawItem += FavoritesSimpleListDrawItem;
        _favoritesSimpleList.Cursor = Cursors.Default;
        UpdateFavoritesSimpleContextMenuState();
        _favoritesSimpleList.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Right && e.Button != MouseButtons.Left)
            {
                return;
            }

            var index = _favoritesSimpleList.IndexFromPoint(e.Location);
            if (index >= 0)
            {
                _favoritesSimpleList.SelectedIndex = index;
                _selectedFavoriteTimelineItem = _favoritesSimpleList.Items[index] as PlaylistItem;
            }
            else if (e.Button == MouseButtons.Right)
            {
                _favoritesSimpleList.ClearSelected();
                _selectedFavoriteTimelineItem = null;
            }
        };
        _favoritesSimpleList.SelectedIndexChanged += (_, _) =>
        {
            _selectedFavoriteTimelineItem = _favoritesSimpleList.SelectedItem as PlaylistItem;
        };
        _favoritesSimpleList.MouseDown += FavoritesSimpleListMouseDown;
        _favoritesSimpleList.MouseMove += FavoritesSimpleListMouseMove;
        _favoritesSimpleList.MouseLeave += FavoritesSimpleListMouseLeave;
        _favoritesSimpleList.MouseWheel += HandleFavoritesSimpleListMouseWheel;
        _favoritesSimpleList.DragOver += FavoritesSimpleListDragOver;
        _favoritesSimpleList.DragDrop += FavoritesSimpleListDragDrop;
        _favoritesSimpleList.DragLeave += (_, _) => ClearFavoritesSimpleDropIndicator();
        _favoritesSimpleList.Paint += FavoritesSimpleListPaintDropIndicator;
        _favoritesSimpleList.AllowDrop = true;
        _favoritesSimpleList.Leave += (_, _) => _favoritesSimpleList.ClearSelected();
        _favoritesGrid.Leave += (_, _) => _favoritesGrid.ClearSelection();
        _favoritesSimpleList.DoubleClick += async (_, _) => await HandleFavoritesSimpleListActionAsync();
        AttachEnterKeyAction(_favoritesSimpleList, HandleFavoritesSimpleListActionAsync);

        _favoritesSeriesBackButton.Text = string.Empty;
        _favoritesSeriesBackButton.AutoSize = false;
        _favoritesSeriesBackButton.Size = new Size(44, 36);
        _favoritesSeriesBackButton.Width = 44;
        _favoritesSeriesBackButton.Dock = DockStyle.Fill;
        _favoritesSeriesBackButton.Height = 36;
        ApplyPlaybackButtonImage(_favoritesSeriesBackButton, BackButtonImageFileName, L("Tilbage", "Back"));
        ConfigureHeaderNavigationButton(_favoritesSeriesBackButton);
        _favoritesSeriesBackButton.Visible = true;
        SetBackButtonAvailable(_favoritesSeriesBackButton, false);
        _favoritesSeriesBackButton.Cursor = Cursors.Hand;
        _favoritesSeriesBackButton.Click += (_, _) => NavigateFavoriteSeriesBack();
        var favoritesHeader = BuildPagedHeader(_favoritesPrevPageButton, _favoritesNextPageButton, _favoritesPageLabel);
        _favoritesPrevPageButton.Click += (_, _) => ChangePage("Favoritter", -1);
        _favoritesNextPageButton.Click += (_, _) => ChangePage("Favoritter", 1);
        if (favoritesHeader is TableLayoutPanel favoritesHeaderLayout)
        {
            favoritesHeaderLayout.Controls.Add(_favoritesSeriesBackButton, 0, 0);
            SetBackButtonAvailable(_favoritesSeriesBackButton, false);
        }
        _favoritesSimpleHost.Controls.Add(CreateCleanListFrame(_favoritesSimpleList, favoritesHeader));

        page.Controls.Add(_favoritesSimpleHost);
        page.Controls.Add(_favoritesEpgHost);
        root.Controls.Add(header, 0, 0);
        root.Controls.Add(epgBody, 0, 1);
        UpdateFavoritesViewMode();

        _clockTimer.Interval = 1000;
        _clockTimer.Tick += (_, _) =>
        {
            UpdateClockAndDateLabels();
            _epgTimelineScroll.Invalidate();
            RefreshCurrentProgramFavoriteTextRows();
        };
        _clockTimer.Start();
        UpdateEpgHeader();
        return page;
    }

    private bool HasPlaylistProfiles() => GetPlaylistProfiles().Count > 0;

    private IReadOnlyList<PlaylistProfile> GetPlaylistProfiles()
    {
        if (_playlistProfiles.Count > 0)
        {
            return _playlistProfiles;
        }

        return _activeProfile is null ? Array.Empty<PlaylistProfile>() : [_activeProfile];
    }

    private void SyncActiveProfile()
    {
        _activeProfile = _playlistProfiles.FirstOrDefault();
    }

    private async Task AddPlaylistAsync()
    {
        var dialog = new CredentialsDialog(null, null, _tvGuideSources);
        CenterButtonTextRecursive(dialog);
        ApplyDialogTheme(dialog);
        if (ShowInMainWindowDialog(dialog) != DialogResult.OK)
        {
            return;
        }

        var newProfile = CreatePlaylistProfileFromDialog(dialog);
        if (HasPlaylistWithSameUsername(newProfile))
        {
            ShowAppMessage("Der findes allerede en streamingtjeneste med samme brugernavn.", "Streamingtjeneste", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _playlistProfiles.Add(newProfile);
        SyncActiveProfile();
        ClearEpgData();
        SaveState();
        try
        {
            await RefreshAsync();
        }
        finally
        {
            SaveState();
        }
    }

    private async Task EditPlaylistAsync()
    {
        var profiles = GetPlaylistProfiles().ToList();
        if (profiles.Count == 0)
        {
            ShowAppMessage("Der er ingen streamingtjeneste at redigere endnu.");
            return;
        }

        var profileToEdit = profiles.Count == 1 ? profiles[0] : SelectPlaylistProfile(profiles, "Redigér streamingtjeneste", "Vælg streamingtjeneste:");
        if (profileToEdit is null)
        {
            return;
        }

        var playlistExpiry = await GetPlaylistExpiryForDialogAsync(profileToEdit);
        var dialog = new CredentialsDialog(profileToEdit, playlistExpiry, _tvGuideSources);
        CenterButtonTextRecursive(dialog);
        ApplyDialogTheme(dialog);
        var dialogResult = ShowInMainWindowDialog(dialog);
        if (dialog.DeleteRequested)
        {
            await DeletePlaylistAsync(profileToEdit);
            return;
        }

        if (dialogResult != DialogResult.OK)
        {
            return;
        }

        if (_playlistProfiles.Count == 0 && _activeProfile is not null)
        {
            _playlistProfiles.Add(_activeProfile);
        }

        var updatedProfile = CreatePlaylistProfileFromDialog(dialog);
        if (HasPlaylistWithSameUsername(updatedProfile, profileToEdit))
        {
            ShowAppMessage("Der findes allerede en streamingtjeneste med samme brugernavn.", "Streamingtjeneste", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var index = _playlistProfiles.FindIndex(profile => ReferenceEquals(profile, profileToEdit) || IsSamePlaylistProfile(profile, profileToEdit));
        if (index >= 0)
        {
            _playlistProfiles[index] = updatedProfile;
        }
        else
        {
            _playlistProfiles.Add(updatedProfile);
        }

        SyncActiveProfile();
        ClearEpgData();
        await RefreshAsync();
        SaveState();
        SetStatusLabelSuccessText("Streamingtjeneste redigeret og opdateret");
    }

    private bool HasPlaylistWithSameUsername(PlaylistProfile profileToCheck, PlaylistProfile? ignoredProfile = null)
    {
        if (profileToCheck.SourceType != PlaylistSourceType.Xtream || string.IsNullOrWhiteSpace(profileToCheck.Username))
        {
            return false;
        }

        return GetPlaylistProfiles().Any(existing =>
            !ReferenceEquals(existing, ignoredProfile)
            && (ignoredProfile is null || !IsSamePlaylistProfile(existing, ignoredProfile))
            && existing.SourceType == PlaylistSourceType.Xtream
            && string.Equals(existing.Username.Trim(), profileToCheck.Username.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    private static PlaylistProfile CreatePlaylistProfileFromDialog(CredentialsDialog dialog)
    {
        return new PlaylistProfile(
            dialog.ListName,
            dialog.SourceType,
            dialog.ServerUrl,
            dialog.Username,
            dialog.Password,
            dialog.M3uUrl,
            dialog.EpgUrls,
            dialog.IncludeChannels,
            dialog.IncludeMovies,
            dialog.IncludeSeries);
    }

    private void ShowSportsEventsSearchDialog()
    {
        if (_tvGuideSources.Count == 0)
        {
            ShowAppMessage(
                L("Der er ikke tilføjet nogen TV-Guides endnu. Tilføj en TV-Guide under Indstillinger > TV-Guide, før du søger.", "No TV Guides have been added yet. Add a TV Guide under Settings > TV Guide before searching."),
                L("Søg i TV-Guide", "Search TV Guide"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        using var dialog = new Form
        {
            Text = L("Søg i TV-Guide", "Search TV Guide"),
            StartPosition = FormStartPosition.CenterParent,
            Width = 760,
            Height = 520,
            MinimumSize = new Size(640, 420)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            ColumnCount = 1,
            RowCount = 4
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var filters = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 3,
            RowCount = 3
        };
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        filters.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        filters.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        filters.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var searchLabel = new Label { Text = L("Søg", "Search"), AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0, 6, 8, 0) };
        var sportsSearchBox = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 12, 6) };
        var dateLabel = new Label { Text = L("Dato", "Date"), AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0, 6, 8, 0) };
        var datePicker = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today, Width = 160, Margin = new Padding(0, 0, 12, 0) };
        var allDatesCheck = new CheckBox { Text = L("Alle datoer", "All dates"), AutoSize = true, Margin = new Padding(0, 4, 12, 0) };
        var dateOptionsPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.LeftToRight, Margin = Padding.Empty };
        dateOptionsPanel.Controls.Add(datePicker);
        dateOptionsPanel.Controls.Add(allDatesCheck);
        var scopeLabel = new Label { Text = L("Søg i", "Search in"), AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0, 6, 8, 0) };
        var favoritesScopeCheck = new CheckBox { Text = L("Favoritter", "Favorites"), Checked = true, AutoSize = true, Margin = new Padding(0, 4, 12, 0) };
        var dkScopeCheck = new CheckBox { Text = "DK", AutoSize = true, Margin = new Padding(0, 4, 12, 0) };
        var ukScopeCheck = new CheckBox { Text = "UK", AutoSize = true, Margin = new Padding(0, 4, 12, 0) };
        var usScopeCheck = new CheckBox { Text = "US", AutoSize = true, Margin = new Padding(0, 4, 12, 0) };
        var scopePanel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.LeftToRight, Margin = Padding.Empty };
        scopePanel.Controls.Add(favoritesScopeCheck);
        scopePanel.Controls.Add(dkScopeCheck);
        scopePanel.Controls.Add(ukScopeCheck);
        scopePanel.Controls.Add(usScopeCheck);
        var searchButton = new Button { Text = L("Søg", "Search"), AutoSize = true, MinimumSize = new Size(90, 28), Margin = Padding.Empty };

        filters.Controls.Add(searchLabel, 0, 0);
        filters.Controls.Add(sportsSearchBox, 1, 0);
        filters.Controls.Add(searchButton, 2, 0);
        filters.Controls.Add(dateLabel, 0, 1);
        filters.Controls.Add(dateOptionsPanel, 1, 1);
        filters.Controls.Add(scopeLabel, 0, 2);
        filters.Controls.Add(scopePanel, 1, 2);
        filters.SetColumnSpan(scopePanel, 2);

        var statusPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2,
            Margin = new Padding(0, 8, 0, 8)
        };
        statusPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        statusPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        var statusLabel = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Text = string.Empty,
            Margin = Padding.Empty
        };
        var searchProgress = new ProgressBar
        {
            Dock = DockStyle.Fill,
            Style = ProgressBarStyle.Marquee,
            MarqueeAnimationSpeed = 30,
            Visible = false,
            Margin = new Padding(8, 0, 0, 0)
        };
        statusPanel.Controls.Add(statusLabel, 0, 0);
        statusPanel.Controls.Add(searchProgress, 1, 0);

        var resultsList = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            GridLines = true
        };
        void ConfigureSearchResultColumns()
        {
            resultsList.Columns.Clear();
            if (allDatesCheck.Checked)
            {
                resultsList.Columns.Add(L("Dato", "Date"), 110);
            }
            resultsList.Columns.Add(L("Tidspunkt", "Time"), 110);
            resultsList.Columns.Add(L("Udsendelse", "Programme"), 330);
            resultsList.Columns.Add(L("Kanal", "Channel"), 230);
            ResizeSearchResultColumns();
        }

        void ResizeSearchResultColumns()
        {
            if (resultsList.ClientSize.Width <= 0 || resultsList.Columns.Count is not (3 or 4))
            {
                return;
            }

            var availableWidth = Math.Max(0, resultsList.ClientSize.Width);
            var dateWidth = allDatesCheck.Checked ? 110 : 0;
            var timeWidth = availableWidth < 560 ? 90 : 110;
            var fixedWidth = dateWidth + timeWidth;
            var channelWidth = Math.Max(140, availableWidth - fixedWidth - 330);
            var programmeWidth = Math.Max(180, availableWidth - fixedWidth - channelWidth);
            channelWidth = Math.Max(140, availableWidth - fixedWidth - programmeWidth);
            var index = 0;
            if (allDatesCheck.Checked)
            {
                resultsList.Columns[index++].Width = dateWidth;
            }
            resultsList.Columns[index++].Width = timeWidth;
            resultsList.Columns[index++].Width = programmeWidth;
            resultsList.Columns[index].Width = channelWidth;
        }

        ConfigureSearchResultColumns();
        resultsList.Resize += (_, _) => ResizeSearchResultColumns();
        allDatesCheck.CheckedChanged += (_, _) =>
        {
            datePicker.Enabled = !allDatesCheck.Checked;
            resultsList.Items.Clear();
            ConfigureSearchResultColumns();
        };
        dialog.Shown += (_, _) => ResizeSearchResultColumns();

        var bottomButtons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
        var closeButton = new Button { Text = L("Luk", "Close"), DialogResult = DialogResult.Cancel, AutoSize = true, Anchor = AnchorStyles.Right };
        var playSelectedButton = new Button { Text = L("Afspil", "Play"), AutoSize = true, Enabled = false, Anchor = AnchorStyles.Right };
        bottomButtons.Controls.Add(closeButton);
        bottomButtons.Controls.Add(playSelectedButton);
        dialog.CancelButton = closeButton;

        layout.Controls.Add(filters, 0, 0);
        layout.Controls.Add(statusPanel, 0, 1);
        layout.Controls.Add(resultsList, 0, 2);
        layout.Controls.Add(bottomButtons, 0, 3);
        dialog.Controls.Add(layout);

        PlaylistItem? GetSelectedSearchResultChannel() => resultsList.SelectedItems.Count > 0 && resultsList.SelectedItems[0].Tag is SportsEventSearchResult result
            ? result.ChannelItem
            : null;
        resultsList.SelectedIndexChanged += (_, _) => playSelectedButton.Enabled = GetSelectedSearchResultChannel() is not null;
        resultsList.DoubleClick += async (_, _) =>
        {
            var channel = GetSelectedSearchResultChannel();
            if (channel is not null)
            {
                await PlayItemAsync(channel);
            }
        };
        playSelectedButton.Click += async (_, _) =>
        {
            var channel = GetSelectedSearchResultChannel();
            if (channel is not null)
            {
                await PlayItemAsync(channel);
            }
        };

        CancellationTokenSource? searchCancellation = null;
        searchButton.Click += async (_, _) =>
        {
            if (searchCancellation is not null)
            {
                searchCancellation.Cancel();
                searchButton.Enabled = false;
                statusLabel.Text = L("Søgning annulleres...", "Cancelling search...");
                searchProgress.Refresh();
                statusPanel.Refresh();
                return;
            }

            var query = sportsSearchBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(query))
            {
                statusLabel.Text = L("Skriv en søgetekst før søgning.", "Enter search text before searching.");
                sportsSearchBox.Focus();
                return;
            }

            var searchScopes = new TvGuideSearchScopes(favoritesScopeCheck.Checked, dkScopeCheck.Checked, ukScopeCheck.Checked, usScopeCheck.Checked);
            if (!searchScopes.HasSelection)
            {
                statusLabel.Text = L("Vælg mindst én kategori før søgning.", "Choose at least one category before searching.");
                return;
            }

            searchButton.Enabled = true;
            sportsSearchBox.Enabled = false;
            datePicker.Enabled = false;
            allDatesCheck.Enabled = false;
            favoritesScopeCheck.Enabled = false;
            dkScopeCheck.Enabled = false;
            ukScopeCheck.Enabled = false;
            usScopeCheck.Enabled = false;
            resultsList.Items.Clear();
            playSelectedButton.Enabled = false;
            searchProgress.Visible = true;
            searchButton.Text = L("Stop søgning", "Stop search");
            searchCancellation = CancellationTokenSource.CreateLinkedTokenSource(_appShutdownCancellation.Token);
            statusLabel.Text = L("Søger efter udsendelser. Det kan godt tage et par minutter...", "Searching for programmes. This can take a couple of minutes...");
            searchProgress.Refresh();
            statusPanel.Refresh();
            await Task.Yield();

            try
            {
                var results = await SearchSportsEpgEventsAsync(query, datePicker.Value.Date, allDatesCheck.Checked, searchScopes, searchCancellation.Token);
                if (dialog.IsDisposed)
                {
                    return;
                }

                foreach (var result in results)
                {
                    var item = allDatesCheck.Checked ? new ListViewItem(result.Date) : new ListViewItem(result.Time);
                    if (allDatesCheck.Checked)
                    {
                        item.SubItems.Add(result.Time);
                    }
                    item.SubItems.Add(result.Event);
                    item.SubItems.Add(result.Channel);
                    item.Tag = result;
                    resultsList.Items.Add(item);
                }

                statusLabel.Text = results.Count == 0
                    ? allDatesCheck.Checked
                        ? L("Ingen resultater fundet.", "No results found.")
                        : L("Ingen resultater fundet for den valgte dato.", "No results found for the selected date.")
                    : string.Format(CultureInfo.CurrentCulture, L("{0} resultat(er) fundet.", "{0} result(s) found."), results.Count);
            }
            catch (OperationCanceledException)
            {
                statusLabel.Text = L("Søgning annulleret.", "Search cancelled.");
            }
            catch (Exception ex)
            {
                statusLabel.Text = L("Kunne ikke søge i TV-Guide.", "Could not search TV Guide.");
                ShowAppMessage(dialog, $"{L("Kunne ikke søge i TV-Guide.", "Could not search TV Guide.")}\n\n{ex.Message}", L("Søg i TV-Guide", "Search TV Guide"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!dialog.IsDisposed)
                {
                    searchProgress.Visible = false;
                    searchButton.Text = L("Søg", "Search");
                    searchButton.Enabled = true;
                    sportsSearchBox.Enabled = true;
                    datePicker.Enabled = !allDatesCheck.Checked;
                    allDatesCheck.Enabled = true;
                    favoritesScopeCheck.Enabled = true;
                    dkScopeCheck.Enabled = true;
                    ukScopeCheck.Enabled = true;
                    usScopeCheck.Enabled = true;
                    searchCancellation?.Dispose();
                    searchCancellation = null;
                }
            }
        };

        CenterButtonTextRecursive(dialog);
        ApplyDialogTheme(dialog);
        dialog.AcceptButton = searchButton;
        dialog.Shown += (_, _) => sportsSearchBox.Focus();
        ShowInMainWindowDialog(dialog);
    }

    private async Task<List<SportsEventSearchResult>> SearchSportsEpgEventsAsync(string query, DateTime date, bool allDates, TvGuideSearchScopes scopes, CancellationToken cancellationToken)
    {
        await EnsureEpgLoadedAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        return await Task.Run(() => SearchSportsEpgEventsCore(query, date, allDates, scopes, cancellationToken), cancellationToken);
    }

    private List<SportsEventSearchResult> SearchSportsEpgEventsCore(string query, DateTime date, bool allDates, TvGuideSearchScopes scopes, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var channels = new List<TvGuideSearchChannel>();
        foreach (var channel in GetTvGuideSearchChannels(scopes))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var epgChannelId = ResolveEpgChannelId(channel);
            cancellationToken.ThrowIfCancellationRequested();
            if (!string.IsNullOrWhiteSpace(epgChannelId))
            {
                channels.Add(new TvGuideSearchChannel(channel, epgChannelId));
            }
        }

        var entriesSnapshot = new Dictionary<string, List<EpgEntry>>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in _epgEntriesByChannel)
        {
            cancellationToken.ThrowIfCancellationRequested();
            entriesSnapshot[pair.Key] = pair.Value.ToList();
        }

        var terms = BuildSportsSearchTerms(query);
        var results = new List<SportsEventSearchResult>();
        foreach (var channel in channels)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(channel.EpgChannelId) || !entriesSnapshot.TryGetValue(channel.EpgChannelId, out var entries))
            {
                continue;
            }

            results.AddRange(ParseFavoriteTvGuideEvents(entries, channel.Item, query, terms, date, allDates, cancellationToken));
        }

        return results
            .GroupBy(result => $"{result.StartUtc:O}|{result.Event}|{result.Channel}", StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderBy(result => result.StartUtc)
            .ThenBy(result => result.Event, StringComparer.OrdinalIgnoreCase)
            .Take(300)
            .ToList();
    }

    private IEnumerable<PlaylistItem> GetTvGuideSearchChannels(TvGuideSearchScopes scopes)
    {
        var channels = new List<PlaylistItem>();
        if (scopes.Favorites)
        {
            channels.AddRange(_favorites.Where(item => item.ItemType == PlaylistItemType.Live));
        }
        if (scopes.Dk)
        {
            channels.AddRange(GetChannelsForSearchCategory("Denmark"));
        }
        if (scopes.Uk)
        {
            channels.AddRange(GetChannelsForSearchCategory("UK"));
        }
        if (scopes.Us)
        {
            channels.AddRange(GetChannelsForSearchCategory("US"));
        }

        return channels
            .GroupBy(GetTvGuideSearchChannelKey, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First());
    }

    private IEnumerable<PlaylistItem> GetChannelsForSearchCategory(string categoryPrefix)
    {
        return _allChannels.Where(channel =>
            (!string.IsNullOrWhiteSpace(channel.CategoryName) && channel.CategoryName.StartsWith(categoryPrefix, StringComparison.OrdinalIgnoreCase))
            || (!string.IsNullOrWhiteSpace(channel.CategoryId) && channel.CategoryId.StartsWith(categoryPrefix, StringComparison.OrdinalIgnoreCase)));
    }

    private static string GetTvGuideSearchChannelKey(PlaylistItem item)
    {
        if (item.ItemId > 0)
        {
            return $"{item.SourceKey}|{item.ItemId}";
        }

        return $"{item.SourceKey}|{item.Url}";
    }

    private IEnumerable<SportsEventSearchResult> ParseFavoriteTvGuideEvents(IEnumerable<EpgEntry> entries, PlaylistItem channel, string query, IReadOnlyList<string> terms, DateTime date, bool allDates, CancellationToken cancellationToken)
    {
        foreach (var entry in entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var localStart = GetEpgDisplayTime(entry.StartUtc);
            if (!allDates && localStart.Date != date.Date)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(entry.Title) || !MatchesSportsSearch(entry.Title, query, terms))
            {
                continue;
            }

            yield return new SportsEventSearchResult(
                entry.StartUtc,
                localStart.ToString("dd-MM-yyyy", CultureInfo.CurrentCulture),
                localStart.ToString("HH:mm", CultureInfo.CurrentCulture),
                entry.Title,
                channel.Name,
                channel);
        }
    }

    private static string[] BuildSportsSearchTerms(string query)
    {
        return query.Split(new[] { ' ', '\t', '\r', '\n', '-', ':', ',', '.', '/', '\\' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(term => term.Trim())
            .Where(term => term.Length >= 2)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static bool MatchesSportsSearch(string searchable, string query, IReadOnlyList<string> terms)
    {
        if (searchable.Contains(query, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return terms.Count > 0 && terms.Any(term => searchable.Contains(term, StringComparison.OrdinalIgnoreCase));
    }

    private sealed record TvGuideSearchScopes(bool Favorites, bool Dk, bool Uk, bool Us)
    {
        public bool HasSelection => Favorites || Dk || Uk || Us;
    }

    private sealed record TvGuideSearchChannel(PlaylistItem Item, string? EpgChannelId);

    private sealed record SportsEventSearchResult(DateTime StartUtc, string Date, string Time, string Event, string Channel, PlaylistItem ChannelItem);

    private void AddTvGuideSource()
    {
        using var dialog = new TvGuideSourceDialog();
        CenterButtonTextRecursive(dialog);
        ApplyDialogTheme(dialog);
        if (ShowInMainWindowDialog(dialog) != DialogResult.OK)
        {
            return;
        }

        var source = new TvGuideSource(dialog.SourceName, new[] { dialog.SourceUrl });
        var name = CreateUniqueTvGuideSourceName(source.Name);
        _tvGuideSources.Add(source with { Name = name });
        SaveState();
        ShowTemporaryStatus("TV-Guide tilføjet.", 5000);
    }

    private void EditTvGuideSources()
    {
        if (_tvGuideSources.Count == 0)
        {
            ShowAppMessage("Der er ingen TV-Guides at redigere endnu.", "Redigér TV-Guide", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new TvGuideSourceManagerDialog(
            _tvGuideSources,
            (message, title) => ShowConfirmationDialog(message, title, MessageBoxButtons.YesNo),
            editDialog =>
            {
                CenterButtonTextRecursive(editDialog);
                ApplyDialogTheme(editDialog);
            });
        CenterButtonTextRecursive(dialog);
        ApplyDialogTheme(dialog);
        if (ShowInMainWindowDialog(dialog) != DialogResult.OK)
        {
            return;
        }

        ApplyTvGuideSourceChanges(dialog.UrlReplacements, dialog.RemovedUrls);
        _tvGuideSources.Clear();
        _tvGuideSources.AddRange(dialog.Sources);
        ClearEpgData();
        SaveState();
        SetStatusLabelSuccessText("TV-Guide redigeret og opdateret");
    }

    private void ApplyTvGuideSourceChanges(IReadOnlyDictionary<string, string> replacements, IReadOnlySet<string> removedUrls)
    {
        if (replacements.Count == 0 && removedUrls.Count == 0)
        {
            return;
        }

        if (_playlistProfiles.Count == 0 && _activeProfile is not null)
        {
            _playlistProfiles.Add(_activeProfile);
        }

        for (var i = 0; i < _playlistProfiles.Count; i++)
        {
            _playlistProfiles[i] = UpdatePlaylistProfileTvGuides(_playlistProfiles[i], replacements, removedUrls);
        }

        SyncActiveProfile();
    }

    private static PlaylistProfile UpdatePlaylistProfileTvGuides(PlaylistProfile profile, IReadOnlyDictionary<string, string> replacements, IReadOnlySet<string> removedUrls)
    {
        var urls = profile.EpgUrls
            .Select(url => replacements.TryGetValue(url, out var replacement) ? replacement : url)
            .Where(url => !removedUrls.Contains(url))
            .Where(url => !string.IsNullOrWhiteSpace(url))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return UpdatePlaylistProfileTvGuideUrls(profile, urls);
    }

    private static PlaylistProfile UpdatePlaylistProfileTvGuideUrls(PlaylistProfile profile, IReadOnlyList<string> tvGuideUrls)
    {
        return new PlaylistProfile(
            profile.Name,
            profile.SourceType,
            profile.ServerUrl,
            profile.Username,
            profile.Password,
            profile.M3uUrl,
            tvGuideUrls,
            profile.IncludeChannels,
            profile.IncludeMovies,
            profile.IncludeSeries);
    }

    private string CreateUniqueTvGuideSourceName(string name)
    {
        var baseName = string.IsNullOrWhiteSpace(name) ? "TV-Guide" : name.Trim();
        var candidate = baseName;
        var index = 2;
        while (_tvGuideSources.Any(source => string.Equals(source.Name, candidate, StringComparison.OrdinalIgnoreCase)))
        {
            candidate = $"{baseName} ({index++})";
        }

        return candidate;
    }

    private void RemovePlaylistTvGuideLinksWithoutSavedSource()
    {
        var allowedUrls = GetSavedTvGuideUrls();
        if (allowedUrls.Count == 0)
        {
            for (var i = 0; i < _playlistProfiles.Count; i++)
            {
                if (_playlistProfiles[i].EpgUrls.Count > 0)
                {
                    _playlistProfiles[i] = UpdatePlaylistProfileTvGuideUrls(_playlistProfiles[i], Array.Empty<string>());
                }
            }

            return;
        }

        for (var i = 0; i < _playlistProfiles.Count; i++)
        {
            var selectedTvGuideUrls = _playlistProfiles[i].EpgUrls
                .Where(allowedUrls.Contains)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (!_playlistProfiles[i].EpgUrls.SequenceEqual(selectedTvGuideUrls, StringComparer.OrdinalIgnoreCase))
            {
                _playlistProfiles[i] = UpdatePlaylistProfileTvGuideUrls(_playlistProfiles[i], selectedTvGuideUrls);
            }
        }
    }

    private HashSet<string> GetSavedTvGuideUrls()
    {
        return _tvGuideSources
            .SelectMany(source => source.Urls)
            .Where(url => !string.IsNullOrWhiteSpace(url))
            .Select(url => url.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private string GetTvGuideDisplayLabel(PlaylistProfile profile, string url)
    {
        var source = _tvGuideSources.FirstOrDefault(item => item.Urls.Any(sourceUrl => string.Equals(sourceUrl, url, StringComparison.OrdinalIgnoreCase)));
        if (source is null)
        {
            return $"{profile.Name}: {GetShortDisplayUrl(url)}";
        }

        return source.Urls.Count == 1
            ? $"{profile.Name}: {source.Name}"
            : $"{profile.Name}: {source.Name} - {GetShortDisplayUrl(url)}";
    }

    private static async Task<DateTimeOffset?> GetPlaylistExpiryForDialogAsync(PlaylistProfile profile)
    {
        if (profile.SourceType != PlaylistSourceType.Xtream)
        {
            return null;
        }

        try
        {
            return await XtreamClient.GetPlaylistExpiryAsync(profile.ServerUrl, profile.Username, profile.Password);
        }
        catch
        {
            return null;
        }
    }

    private async Task ShowCheckExpiryDialogAsync()
    {
        using var dialog = new Form
        {
            Text = L("Tjek udløbsdato", "Check expiry date"),
            StartPosition = FormStartPosition.CenterParent,
            Width = 560,
            Height = 380,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MinimizeBox = false,
            MaximizeBox = false
        };

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 8, Padding = new Padding(12) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < 5; i++)
        {
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        }
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 90));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));

        var sourceTypeBox = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        sourceTypeBox.Items.AddRange(new object[] { "Xtream", "M3U" });
        sourceTypeBox.SelectedIndex = 0;
        var m3uBox = new TextBox { Dock = DockStyle.Fill };
        var serverBox = new TextBox { Dock = DockStyle.Fill };
        var usernameBox = new TextBox { Dock = DockStyle.Fill };
        var passwordBox = new TextBox { Dock = DockStyle.Fill, UseSystemPasswordChar = true };
        var resultLabel = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font(Font.FontFamily, Font.Size * 2f, FontStyle.Bold)
        };
        var checkButton = new Button { Text = "Tjek", AutoSize = true, Font = new Font(Font, FontStyle.Bold) };
        var cancelButton = new Button { Text = "Annuller", DialogResult = DialogResult.Cancel, AutoSize = true };
        var buttons = new Panel { Dock = DockStyle.Fill };
        buttons.Controls.Add(checkButton);
        buttons.Controls.Add(cancelButton);
        void PositionButtons()
        {
            const int buttonGap = 8;
            var totalButtonWidth = checkButton.Width + buttonGap + cancelButton.Width;
            var buttonY = Math.Max(0, (buttons.ClientSize.Height - Math.Max(checkButton.Height, cancelButton.Height)) / 2);
            var startX = Math.Max(0, buttons.ClientSize.Width - totalButtonWidth);
            checkButton.Location = new Point(startX, buttonY);
            cancelButton.Location = new Point(startX + checkButton.Width + buttonGap, buttonY);
        }
        buttons.Resize += (_, _) => PositionButtons();

        var m3uLabel = AddDialogRow(root, 1, "M3U-link:", m3uBox);
        var usernameLabel = AddDialogRow(root, 1, "Brugernavn:", usernameBox);
        var passwordLabel = AddDialogRow(root, 2, "Adgangskode:", passwordBox);
        var serverLabel = AddDialogRow(root, 3, "Server URL:", serverBox);
        AddDialogRow(root, 0, "Type:", sourceTypeBox);
        root.Controls.Add(resultLabel, 0, 5);
        root.SetColumnSpan(resultLabel, 2);
        root.Controls.Add(buttons, 0, 7);
        root.SetColumnSpan(buttons, 2);

        void ApplySourceTypeFields()
        {
            var isM3u = string.Equals(sourceTypeBox.SelectedItem?.ToString(), "M3U", StringComparison.OrdinalIgnoreCase);
            m3uLabel.Visible = isM3u;
            m3uBox.Visible = isM3u;
            serverLabel.Visible = !isM3u;
            serverBox.Visible = !isM3u;
            usernameLabel.Visible = !isM3u;
            usernameBox.Visible = !isM3u;
            passwordLabel.Visible = !isM3u;
            passwordBox.Visible = !isM3u;
            resultLabel.Text = string.Empty;
        }

        sourceTypeBox.SelectedIndexChanged += (_, _) => ApplySourceTypeFields();
        ApplySourceTypeFields();

        checkButton.Click += async (_, _) =>
        {
            checkButton.Enabled = false;
            resultLabel.Text = "Tjekker...";
            try
            {
                var server = serverBox.Text.Trim();
                var username = usernameBox.Text.Trim();
                var password = passwordBox.Text;
                if (string.Equals(sourceTypeBox.SelectedItem?.ToString(), "M3U", StringComparison.OrdinalIgnoreCase))
                {
                    if (!TryParseXtreamCredentialsFromM3uUrl(m3uBox.Text, out var parsedServer, out var parsedUsername, out var parsedPassword))
                    {
                        resultLabel.Text = "Indsæt et M3U-link.";
                        return;
                    }

                    server = parsedServer;
                    username = parsedUsername;
                    password = parsedPassword;
                }

                if (string.IsNullOrWhiteSpace(server) || string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                {
                    resultLabel.Text = "Udfyld felterne.";
                    return;
                }

                var expiry = await XtreamClient.GetPlaylistExpiryAsync(server, username, password, _appShutdownCancellation.Token);
                resultLabel.Text = expiry.HasValue
                    ? FormatExpiryDate(expiry.Value)
                    : "Ingen udløbsdato";
            }
            catch (Exception ex)
            {
                resultLabel.Text = $"Kunne ikke tjekke udløbsdato: {ex.Message}";
            }
            finally
            {
                checkButton.Enabled = true;
            }
        };

        dialog.Controls.Add(root);
        dialog.AcceptButton = checkButton;
        dialog.CancelButton = cancelButton;
        ApplyDialogTheme(dialog);
        CenterButtonTextRecursive(dialog);
        PositionButtons();
        ShowInMainWindowDialog(dialog);
    }

    private static Label AddDialogRow(TableLayoutPanel root, int row, string label, Control control)
    {
        var labelControl = new Label { Text = RemoveTrailingHeadingColon(label), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        root.Controls.Add(labelControl, 0, row);
        root.Controls.Add(control, 1, row);
        return labelControl;
    }

    private static string FormatExpiryDate(DateTimeOffset expiry)
    {
        return expiry.ToLocalTime().ToString("d. MMMM yyyy", CultureInfo.GetCultureInfo("da-DK"));
    }

    private static bool TryParseXtreamCredentialsFromM3uUrl(string m3uUrl, out string serverUrl, out string username, out string password)
    {
        serverUrl = string.Empty;
        username = string.Empty;
        password = string.Empty;
        if (!Uri.TryCreate(m3uUrl.Trim(), UriKind.Absolute, out var uri))
        {
            return false;
        }

        var query = ParseQueryString(uri.Query);
        if (!query.TryGetValue("username", out var parsedUsername) || !query.TryGetValue("password", out var parsedPassword))
        {
            return false;
        }

        username = parsedUsername;
        password = parsedPassword;
        serverUrl = uri.GetLeftPart(UriPartial.Authority);
        return true;
    }

    private static Dictionary<string, string> ParseQueryString(string query)
    {
        return query.TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Split('=', 2))
            .Where(parts => parts.Length == 2)
            .ToDictionary(
                parts => Uri.UnescapeDataString(parts[0]),
                parts => Uri.UnescapeDataString(parts[1].Replace("+", " ")),
                StringComparer.OrdinalIgnoreCase);
    }

    private async Task DeletePlaylistAsync(PlaylistProfile? preselectedProfile = null)
    {
        var profiles = GetPlaylistProfiles().ToList();
        if (profiles.Count == 0)
        {
            ShowAppMessage("Der er ingen streamingtjeneste at slette endnu.");
            return;
        }

        var profileToDelete = preselectedProfile ?? (profiles.Count == 1 ? profiles[0] : SelectPlaylistProfile(profiles, "Slet streamingtjeneste", "Vælg streamingtjeneste:"));
        if (profileToDelete is null)
        {
            return;
        }

        var confirmationText = $"Vil du slette streamingtjenesten '{profileToDelete.Name}'?"
            + "\n\nDette fjerner også cachede kanaler, film, serier og TV-Guide-data for alle viste lister, og de resterende streamingtjenester hentes igen.";
        var result = ShowConfirmationDialog(
            confirmationText,
            "Slet streamingtjeneste",
            MessageBoxButtons.YesNo);

        if (result != DialogResult.Yes)
        {
            return;
        }

        await StopPlaybackForDeletedPlaylistAsync();

        if (_playlistProfiles.Count == 0 && _activeProfile is not null)
        {
            _playlistProfiles.Add(_activeProfile);
        }
        _playlistProfiles.RemoveAll(profile => ReferenceEquals(profile, profileToDelete) || IsSamePlaylistProfile(profile, profileToDelete));
        SyncActiveProfile();

        _favorites.Clear();
        _favoriteEpgOverrides.Clear();
        _favoriteChannelImages.Clear();
        _watchedEpisodeKeys.Clear();
        _episodePlaybackPositions.Clear();
        _hiddenCategoryIds.Clear();
        _hiddenMovieCategories.Clear();
        _hiddenSeriesCategories.Clear();
        ClearFavoriteChannelImageCache();
        ResetDeletedPlaylistViewState();

        if (_playlistProfiles.Count == 0)
        {
            _allChannels.Clear();
            _allMovies.Clear();
            _allSeries.Clear();
            _seriesProfileByUrl.Clear();
            ClearEpgData();
            ClearAllPlaylistViews();
            await RefreshFavoritesGridAsync(loadEpgDetails: false);
            BuildEpgTimelineSafely();
            _statusLabel.Text = "Streamingtjeneste slettet.";
        }
        else
        {
            await RefreshAsync();
            _statusLabel.Text = "Streamingtjeneste slettet. Resterende streamingtjenester er opdateret.";
        }

        SaveState();
    }

    private static bool IsSamePlaylistProfile(PlaylistProfile left, PlaylistProfile right)
    {
        return string.Equals(left.Name, right.Name, StringComparison.Ordinal)
            && left.SourceType == right.SourceType
            && string.Equals(left.ServerUrl, right.ServerUrl, StringComparison.Ordinal)
            && string.Equals(left.Username, right.Username, StringComparison.Ordinal)
            && string.Equals(left.Password, right.Password, StringComparison.Ordinal)
            && string.Equals(left.M3uUrl, right.M3uUrl, StringComparison.Ordinal)
            && left.IncludeChannels == right.IncludeChannels
            && left.IncludeMovies == right.IncludeMovies
            && left.IncludeSeries == right.IncludeSeries
            && left.EpgUrls.SequenceEqual(right.EpgUrls, StringComparer.OrdinalIgnoreCase);
    }

    private PlaylistProfile? SelectPlaylistProfile(IReadOnlyList<PlaylistProfile> profiles, string title, string prompt)
    {
        using var dialog = new Form
        {
            Text = title,
            Width = 460,
            Height = 180,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            StartPosition = FormStartPosition.CenterParent
        };
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(10) };
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        var label = new Label { Text = prompt, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        var combo = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        foreach (var profile in profiles)
        {
            combo.Items.Add(profile);
        }
        combo.SelectedIndex = 0;
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 8, 0, 0) };
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Width = 90 };
        var cancel = new Button { Text = "Annuller", DialogResult = DialogResult.Cancel, Width = 90 };
        buttons.Controls.Add(ok);
        buttons.Controls.Add(cancel);
        grid.Controls.Add(label, 0, 0);
        grid.Controls.Add(combo, 0, 1);
        grid.Controls.Add(buttons, 0, 2);
        dialog.Controls.Add(grid);
        dialog.AcceptButton = ok;
        dialog.CancelButton = cancel;
        CenterButtonTextRecursive(dialog);
        ApplyDialogTheme(dialog);
        return ShowInMainWindowDialog(dialog) == DialogResult.OK ? combo.SelectedItem as PlaylistProfile : null;
    }

    private void ClearEpgData()
    {
        _epgLoadedFromUrl = false;
        _epgEntriesByChannel.Clear();
        _epgChannelAliases.Clear();
        _epgCache.Clear();
        _favoriteCurrentProgramTitleCache.Clear();
    }

    private void ResetDeletedPlaylistViewState()
    {
        _activeSeriesItem = null;
        _activeSeriesSeason = null;
        _activeChannelCategoryId = null;
        _activeChannelCategorySourceKey = null;
        _channelBrowserMode = BrowserMode.Root;
        _seriesBrowserMode = BrowserMode.Root;
        _seriesSearchTermBeforeDrilldown = null;
        _seriesSeasonsCache.Clear();
        _seriesEpisodesBySeason.Clear();
        _channelsPageIndex = 0;
        _moviesPageIndex = 0;
        _seriesPageIndex = 0;
        _channelsRootPageBeforeDrilldown = 0;
        _seriesRootPageBeforeDrilldown = 0;
        _seriesSeasonsPageBeforeDrilldown = 0;
        _frontSearchBox.Clear();
    }

    private void ClearAllPlaylistViews()
    {
        BindObjectPage(_channelsList, Array.Empty<object>(), ref _channelsPageIndex, _channelsPageLabel, _channelsPrevPageButton, _channelsNextPageButton);
        BindPage(_moviesList, Array.Empty<PlaylistItem>(), ref _moviesPageIndex, _moviesPageLabel, _moviesPrevPageButton, _moviesNextPageButton);
        BindPage(_seriesList, Array.Empty<PlaylistItem>(), ref _seriesPageIndex, _seriesPageLabel, _seriesPrevPageButton, _seriesNextPageButton);
        BindObjectList(_channelCategoriesList, Array.Empty<object>());
        BindObjectList(_seriesSeasonsList, Array.Empty<object>());
        BindObjectList(_seriesEpisodesList, Array.Empty<object>());
        SetBackButtonAvailable(_channelsBackButton, false);
        SetBackButtonAvailable(_seriesBackButton, false);
    }


    private async Task StopPlaybackForDeletedPlaylistAsync()
    {
        foreach (var recording in _activeLiveRecordings.ToArray())
        {
            await StopLiveRecordingAsync(recording, "Optagelse stoppet, fordi streamingtjenesten blev slettet.");
        }

        SuppressLiveAutoRestart();
        _mediaPlayer.Pause();
        _mediaPlayer.Stop();
        _mediaPlayer.SetRenderer(null);
        _activeRendererName = null;
        _playbackTimer.Stop();
        _currentPlayingItem = null;
        UpdateVlcButtonState();
        UpdatePlayPauseButtonText();
        _progressSlider.Value = 0;
        _progressLabel.Text = "00:00 / 00:00";
        UpdateRecordingUi();
        ShowIdleScreenImageIfNeeded();
    }

    private void QueueStartupRefreshesUntilNetworkAvailable()
    {
        _pendingStartupPlaylistRefresh = GetSelectedStartupPlaylistProfiles().Count > 0;
        _pendingStartupEpgRefresh = GetSelectedStartupEpgProfiles().Count > 0;
        RunPendingStartupRefreshesWhenOnline();
    }

    private void RunPendingStartupRefreshesWhenOnline()
    {
        if (!_pendingStartupPlaylistRefresh && !_pendingStartupEpgRefresh)
        {
            _startupNetworkRetryTimer.Stop();
            return;
        }

        if (!NetworkInterface.GetIsNetworkAvailable())
        {
            _startupNetworkRetryTimer.Start();
            SetStatusLabelPlainText("Ingen internetforbindelse. Opdaterer automatisk, når internet registreres.");
            return;
        }

        _startupNetworkRetryTimer.Stop();
        if (_pendingStartupPlaylistRefresh)
        {
            _pendingStartupPlaylistRefresh = false;
            _ = RefreshPlaylistAtStartupInBackgroundAsync();
        }

        if (_pendingStartupEpgRefresh)
        {
            _pendingStartupEpgRefresh = false;
            _ = RefreshEpgAtStartupInBackgroundAsync();
        }
    }

    private async Task RefreshPlaylistAtStartupInBackgroundAsync()
    {
        var profiles = GetSelectedStartupPlaylistProfiles().ToList();
        if (profiles.Count == 0)
        {
            return;
        }

        try
        {
            if (_appShutdownCancellation.IsCancellationRequested)
            {
                return;
            }

            var progress = CreatePlaylistRefreshProgressReporter();
            var result = await LoadPlaylistDataInBackgroundAsync(profiles, progress);
            if (_appShutdownCancellation.IsCancellationRequested)
            {
                return;
            }
            var allProfileCount = GetPlaylistProfiles().Count;
            var refreshedSourceKeys = profiles.Count == allProfileCount
                ? null
                : profiles.Select(profile => profile.SourceKey).ToHashSet(StringComparer.OrdinalIgnoreCase);
            BeginInvokeIfReady(async () =>
            {
                await ApplyPlaylistRefreshResultAsync(result, refreshVisibleViews: false, refreshedSourceKeys: refreshedSourceKeys);
                QueueEpgRefreshInBackground();
                SaveState();
            });
        }
        catch
        {
            // Ignorer opstartsfejl, så appens funktioner ikke påvirkes af baggrundsopdateringen.
        }
    }

    private async Task<PlaylistRefreshResult> LoadPlaylistDataInBackgroundAsync(IReadOnlyList<PlaylistProfile> profiles, IProgress<int>? progress = null)
    {
        var allChannels = new List<PlaylistItem>();
        var allMovies = new List<PlaylistItem>();
        var allSeries = new List<PlaylistItem>();
        var seriesProfileByUrl = new Dictionary<string, PlaylistProfile>(StringComparer.OrdinalIgnoreCase);
        var processedProfiles = 0;
        var totalProfiles = Math.Max(1, profiles.Count);
        progress?.Report(0);

        var maxConcurrency = Math.Min(Math.Max(1, Environment.ProcessorCount), 4);
        using var concurrency = new SemaphoreSlim(maxConcurrency);
        var loadTasks = profiles.Select(async profile =>
        {
            _appShutdownCancellation.Token.ThrowIfCancellationRequested();
            await concurrency.WaitAsync(_appShutdownCancellation.Token).ConfigureAwait(false);
            try
            {
                var catalog = await LoadPlaylistCatalogAsync(profile).ConfigureAwait(false);
                return (Profile: profile, Catalog: catalog);
            }
            finally
            {
                concurrency.Release();
                var processed = Interlocked.Increment(ref processedProfiles);
                progress?.Report(Math.Min(100, processed * 100 / totalProfiles));
            }
        }).ToList();

        var profileCatalogs = await Task.WhenAll(loadTasks).ConfigureAwait(false);
        foreach (var (profile, catalog) in profileCatalogs)
        {
            allChannels.AddRange(catalog.Channels.Select(item => item with { SourceKey = profile.SourceKey }));
            allMovies.AddRange(catalog.Movies.Select(item => item with { SourceKey = profile.SourceKey }));
            allSeries.AddRange(catalog.Series.Select(item => item with { SourceKey = profile.SourceKey }));
            foreach (var series in catalog.Series)
            {
                if (!string.IsNullOrWhiteSpace(series.Url))
                {
                    seriesProfileByUrl[series.Url] = profile;
                }
            }
        }

        progress?.Report(100);
        return new PlaylistRefreshResult(allChannels, allMovies, allSeries, seriesProfileByUrl);
    }

    private IProgress<int> CreatePlaylistRefreshProgressReporter()
    {
        return new Progress<int>(SetPlaylistRefreshProgressStatus);
    }

    private void SetPlaylistRefreshProgressStatus(int percent)
    {
        var safePercent = Math.Max(0, Math.Min(100, percent));
        if (safePercent >= 100)
        {
            SetStatusLabelSuccessText("Streamingtjeneste opdateret");
            return;
        }

        var message = "Streamingtjeneste opdateres...";
        if (InvokeRequired)
        {
            BeginInvokeIfReady(() => SetStatusLabelPlainText(message));
            return;
        }

        SetStatusLabelPlainText(message);
    }

    private async Task ApplyPlaylistRefreshResultAsync(PlaylistRefreshResult result, bool refreshVisibleViews, IReadOnlySet<string>? refreshedSourceKeys = null)
    {
        if (refreshedSourceKeys is null)
        {
            _allChannels.Clear();
            _allMovies.Clear();
            _allSeries.Clear();
            _seriesProfileByUrl.Clear();
        }
        else
        {
            _allChannels.RemoveAll(item => !string.IsNullOrWhiteSpace(item.SourceKey) && refreshedSourceKeys.Contains(item.SourceKey));
            _allMovies.RemoveAll(item => !string.IsNullOrWhiteSpace(item.SourceKey) && refreshedSourceKeys.Contains(item.SourceKey));
            _allSeries.RemoveAll(item => !string.IsNullOrWhiteSpace(item.SourceKey) && refreshedSourceKeys.Contains(item.SourceKey));
            foreach (var key in _seriesProfileByUrl.Where(pair => refreshedSourceKeys.Contains(pair.Value.SourceKey)).Select(pair => pair.Key).ToList())
            {
                _seriesProfileByUrl.Remove(key);
            }
        }

        _allChannels.AddRange(result.Channels);
        _allMovies.AddRange(result.Movies);
        _allSeries.AddRange(result.Series);
        foreach (var pair in result.SeriesProfileByUrl)
        {
            _seriesProfileByUrl[pair.Key] = pair.Value;
        }
        _seriesSeasonsCache.Clear();
        _epgCache.Clear();
        _favoriteCurrentProgramTitleCache.Clear();

        if (refreshVisibleViews)
        {
            ApplySearchFilter();
            await RefreshFavoritesGridAsync(loadEpgDetails: false, rebuildTimeline: false);
        }
    }

    private async Task RefreshAllAsync()
    {
        if (_playlistRefreshInProgress || _epgRefreshInProgress)
        {
            return;
        }

        var profiles = GetPlaylistProfiles();
        var epgProfiles = GetEpgLoadProfilesForKeys(null);
        if (profiles.Count == 0 && epgProfiles.Count == 0)
        {
            ShowTemporaryStatus("Der er ingen streamingtjenester eller TV-Guides at opdatere.", 5000);
            return;
        }

        try
        {
            SetStatusLabelPlainText("Alt opdateres...");
            if (profiles.Count > 0)
            {
                await RefreshAsync(profiles, silent: true, refreshEpgAfterwards: false, throwOnError: true);
            }

            if (epgProfiles.Count > 0)
            {
                await RefreshEpgAsync(epgProfiles, silent: true, updateStatus: false, throwOnError: true);
            }

            SetStatusLabelSuccessText("Alt er opdateret");
        }
        catch (Exception ex)
        {
            ShowAppMessage($"Alt kunne ikke opdateres.\n\n{ex.Message}", "Opdatér alt", MessageBoxButtons.OK, MessageBoxIcon.Error);
            ShowTemporaryStatus("Opdatering fejlede.", 5000);
        }
    }

    private async Task RefreshAsync(IReadOnlyList<PlaylistProfile>? selectedProfiles = null, bool silent = false, bool refreshEpgAfterwards = true, bool throwOnError = false)
    {
        var allProfiles = GetPlaylistProfiles();
        var profiles = selectedProfiles ?? allProfiles;
        if (profiles.Count == 0)
        {
            if (!silent)
            {
                ShowAppMessage("Tilføj en streamingtjeneste først.");
            }
            return;
        }

        if (_playlistRefreshInProgress)
        {
            return;
        }

        _playlistRefreshInProgress = true;
        try
        {
            if (!silent)
            {
                SetPlaylistRefreshProgressStatus(0);
            }

            var progress = silent ? null : CreatePlaylistRefreshProgressReporter();
            var result = await LoadPlaylistDataInBackgroundAsync(profiles, progress);
            var refreshedSourceKeys = profiles.Count == allProfiles.Count
                ? null
                : profiles.Select(profile => profile.SourceKey).ToHashSet(StringComparer.OrdinalIgnoreCase);
            await ApplyPlaylistRefreshResultAsync(result, refreshVisibleViews: true, refreshedSourceKeys: refreshedSourceKeys);

            if (!silent)
            {
                SetStatusLabelSuccessText("Streamingtjeneste opdateret");
            }

            if (refreshEpgAfterwards)
            {
                QueueEpgRefreshInBackground();
            }
            _ = CheckAndShowExpiryWarningsAsync();
        }
        catch (Exception ex)
        {
            if (throwOnError)
            {
                throw;
            }

            if (!silent)
            {
                ShowAppMessage($"Kunne ikke hente data fra streamingtjeneste.\n\n{ex.Message}", "Fejl", MessageBoxButtons.OK, MessageBoxIcon.Error);
                _statusLabel.Text = "Opdatering fejlede.";
            }
        }
        finally
        {
            _playlistRefreshInProgress = false;
        }
    }

    private async Task<M3uCatalog> LoadPlaylistCatalogAsync(PlaylistProfile profile)
    {
        _appShutdownCancellation.Token.ThrowIfCancellationRequested();
        if (profile.SourceType == PlaylistSourceType.Xtream)
        {
            var catalog = await XtreamClient.LoadCatalogAsync(profile.ServerUrl, profile.Username, profile.Password, _appShutdownCancellation.Token);
            return FilterCatalogForProfile(new M3uCatalog(catalog.LiveChannels, catalog.Movies, catalog.Series), profile);
        }

        return FilterCatalogForProfile(await LoadM3uCatalogAsync(profile.M3uUrl, _appShutdownCancellation.Token), profile);
    }


    private static M3uCatalog FilterCatalogForProfile(M3uCatalog catalog, PlaylistProfile profile)
    {
        return new M3uCatalog(
            profile.IncludeChannels ? catalog.Channels : Array.Empty<PlaylistItem>(),
            profile.IncludeMovies ? catalog.Movies : Array.Empty<PlaylistItem>(),
            profile.IncludeSeries ? catalog.Series : Array.Empty<PlaylistItem>());
    }
    private async Task CheckAndShowExpiryWarningsAsync()
    {
        if (!_showExpiryNotifications)
        {
            HideExpiryWarningImage();
            HideSubscriptionExpiryPopup();
            return;
        }

        var warningShown = false;

        foreach (var profile in GetPlaylistProfiles().Where(x => x.SourceType == PlaylistSourceType.Xtream))
        {
            if (_appShutdownCancellation.IsCancellationRequested)
            {
                return;
            }

            try
            {
                var expiry = await XtreamClient.GetPlaylistExpiryAsync(profile.ServerUrl, profile.Username, profile.Password, _appShutdownCancellation.Token);
                if (_appShutdownCancellation.IsCancellationRequested)
                {
                    return;
                }

                if (expiry.HasValue)
                {
                    warningShown |= ShowSubscriptionExpiryWarning(expiry.Value);
                }
            }
            catch
            {
                // Ignorer fejl ved opslag af udløbsdato.
            }
        }

        if (!warningShown)
        {
            HideExpiryWarningImage();
        }
    }

    private bool ShowSubscriptionExpiryWarning(DateTimeOffset expiryDate)
    {
        var daysLeft = (int)Math.Ceiling((expiryDate.ToLocalTime().Date - DateTime.Now.Date).TotalDays);
        if (daysLeft > 3)
        {
            return false;
        }

        ShowExpiryWarningImage(daysLeft);
        ShowSubscriptionExpiryPopup(daysLeft);
        return true;
    }

    private void InitializeInAppExpiryPopup()
    {
        _expiryPopupPanel.Visible = false;
        _expiryPopupPanel.BackColor = Color.FromArgb(180, 0, 0);
        _expiryPopupPanel.ForeColor = Color.White;
        _expiryPopupPanel.Width = 520;
        _expiryPopupPanel.Height = 160;
        _expiryPopupPanel.Padding = new Padding(18);
        _expiryPopupPanel.BorderStyle = BorderStyle.FixedSingle;

        _expiryPopupLabel.AutoSize = false;
        _expiryPopupLabel.Dock = DockStyle.None;
        _expiryPopupLabel.TextAlign = ContentAlignment.MiddleCenter;
        _expiryPopupLabel.Font = new Font(Font.FontFamily, 14, FontStyle.Bold);
        _expiryPopupLabel.ForeColor = Color.White;
        _expiryPopupLabel.BackColor = Color.Transparent;

        _expiryPopupCloseButton.Text = "OK";
        _expiryPopupCloseButton.Width = 100;
        _expiryPopupCloseButton.Height = 34;
        _expiryPopupCloseButton.Anchor = AnchorStyles.None;
        _expiryPopupCloseButton.BackColor = Color.DarkRed;
        _expiryPopupCloseButton.ForeColor = Color.White;
        _expiryPopupCloseButton.FlatStyle = FlatStyle.Flat;
        _expiryPopupCloseButton.FlatAppearance.BorderColor = Color.White;
        _expiryPopupCloseButton.Cursor = Cursors.Hand;
        _expiryPopupCloseButton.Click += (_, _) => HideSubscriptionExpiryPopup();
        _expiryPopupCloseButton.MouseDown += (_, _) => HideSubscriptionExpiryPopup();

        _expiryPopupPanel.Controls.Add(_expiryPopupLabel);
        _expiryPopupPanel.Controls.Add(_expiryPopupCloseButton);
        _expiryPopupPanel.Resize += (_, _) => PositionExpiryPopupChildren();
        _expiryPopupTimer.Tick += (_, _) => HideSubscriptionExpiryPopup();
        Controls.Add(_expiryPopupPanel);
        PositionExpiryPopup();
    }

    private void ShowSubscriptionExpiryPopup(int daysLeft)
    {
        _expiryPopupLabel.Text = daysLeft switch
        {
            < 0 => "Streamingtjeneste er udløbet",
            0 => "Streamingtjeneste udløber i dag",
            1 => "Streamingtjeneste udløber om 1 dag",
            _ => $"Streamingtjeneste udløber om {daysLeft} dage"
        };
        PositionExpiryPopup();
        _expiryPopupCloseButton.Enabled = true;
        _expiryPopupPanel.Visible = true;
        _expiryPopupPanel.BringToFront();
        _expiryPopupCloseButton.BringToFront();
        _expiryPopupTimer.Stop();
        _expiryPopupTimer.Interval = 10000;
        _expiryPopupTimer.Start();
    }

    private void HideSubscriptionExpiryPopup()
    {
        _expiryPopupTimer.Stop();
        _expiryPopupPanel.Visible = false;
    }

    private void PositionExpiryPopup()
    {
        if (_expiryPopupPanel.Parent is null)
        {
            return;
        }

        _expiryPopupPanel.Location = new Point(
            Math.Max(0, (ClientSize.Width - _expiryPopupPanel.Width) / 2),
            Math.Max(0, (ClientSize.Height - _expiryPopupPanel.Height) / 2));
        PositionExpiryPopupChildren();
    }

    private void PositionExpiryPopupChildren()
    {
        var buttonBottomMargin = 12;
        var contentPadding = 18;
        var buttonY = Math.Max(contentPadding, _expiryPopupPanel.ClientSize.Height - _expiryPopupCloseButton.Height - buttonBottomMargin);

        _expiryPopupLabel.Bounds = new Rectangle(
            contentPadding,
            contentPadding,
            Math.Max(0, _expiryPopupPanel.ClientSize.Width - (contentPadding * 2)),
            Math.Max(0, buttonY - contentPadding - 8));

        _expiryPopupCloseButton.Location = new Point(
            Math.Max(0, (_expiryPopupPanel.ClientSize.Width - _expiryPopupCloseButton.Width) / 2),
            buttonY);
        _expiryPopupCloseButton.BringToFront();
    }

    private void InitializeInAppDialogHost()
    {
        _inAppDialogOverlay.Visible = false;
        _inAppDialogOverlay.Dock = DockStyle.Fill;
        _inAppDialogOverlay.BackColor = Color.FromArgb(22, 24, 28);

        _inAppDialogHost.Visible = false;
        _inAppDialogHost.BorderStyle = BorderStyle.FixedSingle;
        _inAppDialogHost.BackColor = BackColor;

        _inAppDialogOverlay.Controls.Add(_inAppDialogHost);
        Controls.Add(_inAppDialogOverlay);
        PositionInAppDialogHost();
    }

    private DialogResult ShowInMainWindowDialog(Form dialog)
    {
        ApplyDialogTheme(dialog);
        return dialog.ShowDialog(this);
    }

    private Size GetInAppDialogHostSize(Size preferredSize)
    {
        var maxWidth = Math.Max(320, ClientSize.Width - 32);
        var maxHeight = Math.Max(240, ClientSize.Height - 32);
        return new Size(
            Math.Min(Math.Max(320, preferredSize.Width), maxWidth),
            Math.Min(Math.Max(180, preferredSize.Height), maxHeight));
    }

    private void PositionInAppDialogHost()
    {
        if (_inAppDialogHost.Parent is null)
        {
            return;
        }

        _inAppDialogHost.Location = new Point(
            Math.Max(0, (_inAppDialogOverlay.ClientSize.Width - _inAppDialogHost.Width) / 2),
            Math.Max(0, (_inAppDialogOverlay.ClientSize.Height - _inAppDialogHost.Height) / 2));
    }

    private void ShowExpiryWarningImage(int daysLeft, int? milliseconds = null)
    {
        if (daysLeft > 3 || WindowState != FormWindowState.Maximized)
        {
            HideExpiryWarningImage();
            return;
        }

        var imageFileName = daysLeft < 0 ? "er.png" : $"{daysLeft}.png";
        var path = Path.Combine(AppContext.BaseDirectory, imageFileName);
        if (!File.Exists(path))
        {
            path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, imageFileName);
        }

        if (!File.Exists(path))
        {
            return;
        }

        using var image = Image.FromFile(path);
        var oldImage = _expiryWarningImageBox.Image;
        _expiryWarningImageBox.Image = new Bitmap(image);
        oldImage?.Dispose();
        _expiryWarningImageBox.Visible = true;
        _expiryWarningImageBox.BringToFront();
        PositionAppLogo();
        _expiryWarningImageTimer.Stop();
        if (milliseconds.HasValue)
        {
            _expiryWarningImageTimer.Interval = Math.Max(1000, milliseconds.Value);
            _expiryWarningImageTimer.Start();
        }
    }

    private void HideExpiryWarningImage()
    {
        _expiryWarningImageTimer.Stop();
        _expiryWarningImageBox.Visible = false;
        PositionAppLogo();
    }

    private sealed record M3uCatalog(
        IReadOnlyList<PlaylistItem> Channels,
        IReadOnlyList<PlaylistItem> Movies,
        IReadOnlyList<PlaylistItem> Series);

    private sealed record PlaylistRefreshResult(
        IReadOnlyList<PlaylistItem> Channels,
        IReadOnlyList<PlaylistItem> Movies,
        IReadOnlyList<PlaylistItem> Series,
        IReadOnlyDictionary<string, PlaylistProfile> SeriesProfileByUrl);

    private async Task<M3uCatalog> LoadM3uCatalogAsync(string m3uUrl, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(m3uUrl))
        {
            throw new InvalidOperationException("M3U link mangler.");
        }

        using var response = await SharedHttpClient.GetAsync(m3uUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);

        var channels = new List<PlaylistItem>();
        var movies = new List<PlaylistItem>();
        var series = new List<PlaylistItem>();
        string? pendingName = null;
        string? pendingTvgId = null;
        string? pendingGroupTitle = null;
        string? pendingLogoUrl = null;
        var sourceOrder = 0;
        while (await reader.ReadLineAsync(cancellationToken) is { } rawLine)
        {
            var line = rawLine.Trim();
            if (line.Length == 0)
            {
                continue;
            }

            if (line.StartsWith("#EXTINF", StringComparison.OrdinalIgnoreCase))
            {
                pendingName = ParseExtinfDisplayName(line);
                pendingTvgId = ParseExtinfAttribute(line, "tvg-id");
                pendingGroupTitle = ParseExtinfAttribute(line, "group-title");
                pendingLogoUrl = ParseExtinfAttribute(line, "tvg-logo");
                continue;
            }

            if (line.StartsWith("#", StringComparison.Ordinal))
            {
                continue;
            }

            var name = string.IsNullOrWhiteSpace(pendingName) ? line : pendingName;
            var itemType = InferM3uItemType(line, pendingGroupTitle, name);
            var item = new PlaylistItem(
                name,
                line,
                itemType,
                CreateStableM3uItemId(line, itemType),
                EpgChannelId: pendingTvgId,
                CategoryId: pendingGroupTitle,
                CategoryName: pendingGroupTitle,
                LogoUrl: pendingLogoUrl,
                SourceOrder: sourceOrder++);
            switch (itemType)
            {
                case PlaylistItemType.Movie:
                    movies.Add(item);
                    break;
                case PlaylistItemType.Series:
                    series.Add(item);
                    break;
                default:
                    channels.Add(item);
                    break;
            }
            pendingName = null;
            pendingTvgId = null;
            pendingGroupTitle = null;
            pendingLogoUrl = null;
        }

        return new M3uCatalog(channels, movies, series);
    }

    private static int CreateStableM3uItemId(string url, PlaylistItemType itemType)
    {
        unchecked
        {
            var hash = 2166136261u;
            foreach (var ch in $"{itemType}:{url}".ToUpperInvariant())
            {
                hash ^= ch;
                hash *= 16777619u;
            }

            var id = (int)(hash & 0x7FFFFFFF);
            return id == 0 ? 1 : id;
        }
    }

    private static PlaylistItemType InferM3uItemType(string url, string? groupTitle, string name)
    {
        var text = $"{groupTitle} {name} {url}".ToLowerInvariant();
        if (text.Contains("series") || text.Contains("serier") || text.Contains("s0") || text.Contains("season"))
        {
            return PlaylistItemType.Series;
        }

        if (text.Contains("movie") || text.Contains("film") || text.Contains("/movie/") || text.Contains("/vod/"))
        {
            return PlaylistItemType.Movie;
        }

        return PlaylistItemType.Live;
    }

    private static string ParseExtinfDisplayName(string line)
    {
        var commaIndex = line.LastIndexOf(',');
        if (commaIndex >= 0 && commaIndex + 1 < line.Length)
        {
            return line[(commaIndex + 1)..].Trim();
        }

        return "Ukendt kanal";
    }

    private static string? ParseExtinfAttribute(string line, string attributeName)
    {
        var token = attributeName + "=\"";
        var index = line.IndexOf(token, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
        {
            return null;
        }

        index += token.Length;
        var end = line.IndexOf('"', index);
        if (end < 0)
        {
            return null;
        }

        return line[index..end].Trim();
    }

    private async Task RefreshEpgAsync(IReadOnlyList<EpgLoadProfile>? selectedProfiles = null, bool silent = false, bool updateStatus = true, bool throwOnError = false)
    {
        await RefreshEpgInBackgroundAsync(silent, selectedProfiles, updateStatus, throwOnError);
    }

    private async Task RefreshEpgAtStartupInBackgroundAsync()
    {
        await RefreshEpgInBackgroundAsync(silent: true, selectedProfiles: GetSelectedStartupEpgProfiles());
    }

    private async Task RefreshEpgInBackgroundAsync(bool silent = true, IReadOnlyList<EpgLoadProfile>? selectedProfiles = null, bool updateStatus = true, bool throwOnError = false)
    {
        if (_appShutdownCancellation.IsCancellationRequested)
        {
            return;
        }

        if (_epgRefreshInProgress)
        {
            return;
        }

        _epgRefreshInProgress = true;
        IProgress<int> progress = new Progress<int>(percent =>
        {
            if (_isClosing || IsDisposed || _appShutdownCancellation.IsCancellationRequested)
            {
                return;
            }

            var safePercent = Math.Max(0, Math.Min(100, percent));
            if (safePercent >= 100)
            {
                if (updateStatus)
                {
                    SetStatusLabelSuccessText("TV-Guide opdateret");
                }
                return;
            }

            if (updateStatus)
            {
                SetStatusLabelPlainText("TV-Guide opdateres...");
            }
        });
        if (updateStatus)
        {
            progress.Report(0);
        }

        try
        {
            var result = await LoadConfiguredEpgDataInBackgroundAsync(selectedProfiles, progress);
            if (!result.LoadedFromUrl && (selectedProfiles?.Count ?? GetEpgLoadProfilesForKeys(null).Count) > 0)
            {
                throw new InvalidOperationException("Ingen TV-Guide kunne indlæses. Kontrollér dine TV-Guide links og prøv igen.");
            }

            if (_appShutdownCancellation.IsCancellationRequested)
            {
                return;
            }

            if (IsDisposed)
            {
                return;
            }

            _epgCache.Clear();
            _favoriteCurrentProgramTitleCache.Clear();
            var refreshedSourceKeys = selectedProfiles is null
                ? null
                : selectedProfiles.Select(profile => profile.SourceKey).ToHashSet(StringComparer.OrdinalIgnoreCase);
            ApplyEpgLoadResult(result, refreshedSourceKeys);
            UpdateEpgHeader();
            RefreshCurrentProgramFavoriteTextRows();
            SaveState();
            progress.Report(100);
        }
        catch (OperationCanceledException)
        {
            // Appen kan lukkes, mens TV-Guide opdateres, uden fejlbesked eller fejltone.
        }
        catch (Exception ex)
        {
            if (throwOnError)
            {
                throw;
            }

            if (!silent && !_isClosing && !_appShutdownCancellation.IsCancellationRequested)
            {
                ShowAppMessage($"TV-Guide kunne ikke opdateres.\n\n{ex.Message}", "TV-Guide", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        finally
        {
            _epgRefreshInProgress = false;
        }
    }

    private void QueueEpgRefreshInBackground()
    {
        if (GetPlaylistProfiles().Any(profile => GetEpgUrlsForProfile(profile).Count > 0))
        {
            _ = RefreshEpgInBackgroundAsync(silent: true, updateStatus: false);
        }
    }

    private void UpdateEpgHeader()
    {
        _epgWindowLabel.Text = string.Empty;
        UpdateClockAndDateLabels();
    }

    private void ApplyHideTabsMode()
    {
        UpdateTabButtonStates();
        UpdateFavoritesViewMode();
        SaveState();
        _ = HandleTabChangedSafelyAsync();
    }

    private void SelectFavoritesSubTab(string tabName, bool refresh = true)
    {
        ResetFavoriteSeriesNavigation();

        _favoritesSubTab = tabName;
        _suppressFavoritesSubTabChanged = true;
        try
        {
            foreach (TabPage page in _favoritesSubTabs.TabPages)
            {
                if (page.Text == tabName)
                {
                    _favoritesSubTabs.SelectedTab = page;
                    break;
                }
            }
        }
        finally
        {
            _suppressFavoritesSubTabChanged = false;
        }

        UpdateTabButtonStates();
        UpdateTvGuideButtonVisibility();
        ScheduleStateSave();
        if (refresh)
        {
            ScheduleFavoritesTabRefresh();
        }
    }

    private void ScheduleFavoritesTabRefresh()
    {
        BeginInvokeIfReady(() => _ = RefreshFavoritesGridAsync(loadEpgDetails: false, rebuildTimeline: false));
    }

    private void UpdateTabButtonStates()
    {
        var selectedMainTab = _tabs.SelectedTab?.Text;
        var hideTabRows = _hideTabsShowFavoritesOnly;
        if (_simpleTabs && !hideTabRows)
        {
            LayoutSimpleTabsNavigationButtons();
        }
        _sidebarNav.Visible = !hideTabRows && _sidebarNavExpanded;
        _localVideosTabButton.Visible = !hideTabRows && _localVideosEnabled;
        _favoritesTabButton.Visible = false;
        _favoritesSubTabsRow.Visible = false;
        ApplySidebarNavState();
        if (_simpleMode || _simpleTabs)
        {
            _favoritesTabButton.Visible = !hideTabRows;
        }

        StyleTabButton(_channelsTabButton, selectedMainTab == "Kanaler" || (!_simpleTabs && selectedMainTab == "Favoritter" && _favoritesSubTab == "Kanaler"));
        StyleTabButton(_moviesTabButton, selectedMainTab == "Film" || (!_simpleTabs && selectedMainTab == "Favoritter" && _favoritesSubTab == "Film"));
        StyleTabButton(_seriesTabButton, selectedMainTab == "Serier" || (!_simpleTabs && selectedMainTab == "Favoritter" && _favoritesSubTab == "Serier"));
        StyleTabButton(_localVideosTabButton, selectedMainTab == "Lokale videoer");
        StyleTabButton(_favoritesTabButton, selectedMainTab == "Favoritter", useFavoriteAccent: true);
        StyleTabButton(_favoriteChannelsSubTabButton, selectedMainTab == "Favoritter" && _favoritesSubTab == "Kanaler", useFavoriteAccent: true);
        StyleTabButton(_favoriteMoviesSubTabButton, selectedMainTab == "Favoritter" && _favoritesSubTab == "Film", useFavoriteAccent: true);
        StyleTabButton(_favoriteSeriesSubTabButton, selectedMainTab == "Favoritter" && _favoritesSubTab == "Serier", useFavoriteAccent: true);
        if (_simpleMode)
        {
            HideAllPageHeaders();
        }
    }

    private void StyleTabButton(Button button, bool selected, bool useFavoriteAccent = false)
    {
        var isSidebarButton = ReferenceEquals(button.Parent, _sidebarNav);
        var isSimpleTabsSubTabButton = _simpleTabs && ReferenceEquals(button.Parent, _favoritesSubTabsRow);
        var isSimpleNavigationButton = isSidebarButton || isSimpleTabsSubTabButton;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = isSimpleNavigationButton ? 0 : 1;
        button.Margin = Padding.Empty;
        button.Padding = Padding.Empty;
        button.AutoSize = false;
        button.UseCompatibleTextRendering = false;
        button.MinimumSize = Size.Empty;
        button.AutoEllipsis = true;
        button.TextAlign = ContentAlignment.MiddleCenter;
        button.ImageAlign = ContentAlignment.MiddleCenter;
        button.TextImageRelation = TextImageRelation.Overlay;
        button.Cursor = isSimpleNavigationButton ? Cursors.Hand : button.Cursor;
        var selectedBack = useFavoriteAccent
            ? (_darkMode ? DarkFavoriteAccent : LightFavoriteAccent)
            : (_darkMode ? DarkAccent : SystemColors.Highlight);
        var hoverBack = useFavoriteAccent
            ? DarkFavoriteAccentHover
            : (_darkMode ? DarkAccentHover : SystemColors.ControlLight);

        if (isSimpleNavigationButton)
        {
            var simpleTabSelectedBack = DarkAccent;
            var simpleTabHoverBack = _simpleTabs
                ? (selected ? simpleTabSelectedBack : DarkAccentHover)
                : hoverBack;
            var simpleTabBack = selected ? simpleTabSelectedBack : DarkInput;
            button.BackColor = (_simpleMode || _simpleTabs)
                ? simpleTabBack
                : _darkMode ? DarkSurface : SystemColors.Control;
            button.ForeColor = _darkMode ? Color.White : SystemColors.ControlText;
            button.FlatAppearance.BorderColor = (_simpleMode || _simpleTabs) ? DarkBorder : button.BackColor;
            button.FlatAppearance.MouseOverBackColor = (_simpleMode || _simpleTabs) ? simpleTabHoverBack : button.BackColor;
            button.FlatAppearance.MouseDownBackColor = (_simpleMode || _simpleTabs) ? simpleTabHoverBack : button.BackColor;
            if (_simpleMode || _simpleTabs)
            {
                var boldMainTab = ReferenceEquals(button, _channelsTabButton)
                    || ReferenceEquals(button, _moviesTabButton)
                    || ReferenceEquals(button, _seriesTabButton)
                    || ReferenceEquals(button, _localVideosTabButton)
                    || ReferenceEquals(button, _favoritesTabButton);
                button.Font = new Font(Font.FontFamily, GetSimpleTabFontSize(button, boldMainTab), boldMainTab ? FontStyle.Bold : FontStyle.Regular);
                button.Image = null;
                button.AutoEllipsis = false;
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderSize = 1;
                button.TextImageRelation = TextImageRelation.Overlay;
                button.TextAlign = ContentAlignment.MiddleCenter;
                button.ImageAlign = ContentAlignment.MiddleCenter;
                CenterButtonText(button);
                ApplySimpleModeTextButtonSize(button);
                return;
            }

            button.Image = GetSidebarButtonImage(button, selected);
            return;
        }

        button.BackColor = selected ? selectedBack : (_darkMode ? DarkPanel : SystemColors.Control);
        button.ForeColor = _darkMode || selected ? Color.White : SystemColors.ControlText;
        button.FlatAppearance.BorderColor = _darkMode ? DarkBorder : Color.Silver;
        button.FlatAppearance.MouseOverBackColor = hoverBack;
        button.FlatAppearance.MouseDownBackColor = selectedBack;
    }

    private float GetSimpleTabFontSize(Button button, bool boldMainTab)
    {
        var style = boldMainTab ? FontStyle.Bold : FontStyle.Regular;
        var preferredSize = Font.Size * (boldMainTab ? 1.2f : 1f);
        if (!_localVideosEnabled || string.IsNullOrWhiteSpace(button.Text))
        {
            return preferredSize;
        }

        var availableWidth = GetSimpleTabAvailableWidth(button);
        if (availableWidth <= 0)
        {
            return preferredSize;
        }

        var minimumSize = Font.Size * 0.9f;
        for (var size = preferredSize; size >= minimumSize; size -= 0.25f)
        {
            using var testFont = new Font(Font.FontFamily, size, style);
            if (TextRenderer.MeasureText(button.Text, testFont).Width + 12 <= availableWidth)
            {
                return size;
            }
        }

        return minimumSize;
    }

    private int GetSimpleTabAvailableWidth(Button button)
    {
        if (ReferenceEquals(button.Parent, _favoritesSubTabsRow))
        {
            return Math.Max(1, (_favoritesSubTabsRow.Width > 0 ? _favoritesSubTabsRow.Width : GetFixedListPanelWidth()) / 3);
        }

        var columnCount = _localVideosEnabled ? 4 : 3;
        var navigationWidth = _sidebarNav.Width > 0
            ? _sidebarNav.Width
            : Math.Max(1, GetFixedListPanelWidth() - GetListPaneLeftMargin());
        return Math.Max(1, navigationWidth / columnCount);
    }

    private Image? GetSidebarButtonImage(Button button, bool selected)
    {
        var imageFileName = button == _channelsTabButton
            ? (selected ? SidebarChannelsSelectedImageFileName : SidebarChannelsImageFileName)
            : button == _moviesTabButton
                ? (selected ? SidebarMoviesSelectedImageFileName : SidebarMoviesImageFileName)
                : button == _seriesTabButton
                    ? (selected ? SidebarSeriesSelectedImageFileName : SidebarSeriesImageFileName)
                    : button == _localVideosTabButton
                        ? (selected ? SidebarLocalVideosSelectedImageFileName : SidebarLocalVideosImageFileName)
                        : null;

        if (string.IsNullOrWhiteSpace(imageFileName))
        {
            return button.Image;
        }

        if (!selected)
        {
            return GetButtonImage(GetSidebarFallbackImageFileName(button), SidebarIconScale);
        }

        var selectedImage = GetButtonImage(imageFileName, SidebarIconScale);
        var selectedKey = imageFileName;
        if (selectedImage is null)
        {
            selectedKey = GetSidebarAlternateSelectedImageFileName(button);
            selectedImage = GetButtonImage(selectedKey, SidebarIconScale);
        }

        selectedImage ??= GetButtonImage(GetSidebarFallbackImageFileName(button), SidebarIconScale);
        return GetLightBlueSidebarIcon(selectedKey, selectedImage);
    }

    private Image? GetLightBlueSidebarIcon(string cacheKey, Image? sourceImage)
    {
        if (sourceImage is null)
        {
            return null;
        }

        var tintedCacheKey = $"sidebar-selected:{cacheKey}:{SidebarIconScale:0.##}";
        if (_buttonImages.TryGetValue(tintedCacheKey, out var cachedImage))
        {
            return cachedImage;
        }

        var tinted = new Bitmap(sourceImage.Width, sourceImage.Height);
        using (var source = new Bitmap(sourceImage))
        {
            for (var y = 0; y < source.Height; y++)
            {
                for (var x = 0; x < source.Width; x++)
                {
                    var pixel = source.GetPixel(x, y);
                    tinted.SetPixel(x, y, Color.FromArgb(pixel.A, 99, 204, 255));
                }
            }
        }

        _buttonImages[tintedCacheKey] = tinted;
        return tinted;
    }

    private string GetSidebarAlternateSelectedImageFileName(Button button) => button == _channelsTabButton
        ? "tvvalgt.png"
        : button == _seriesTabButton
            ? "seriervalgt.png"
            : button == _localVideosTabButton
                ? "lokalvalgt.png"
                : string.Empty;

    private string GetSidebarFallbackImageFileName(Button button) => button == _channelsTabButton
        ? SidebarChannelsImageFileName
        : button == _moviesTabButton
            ? SidebarMoviesImageFileName
            : button == _seriesTabButton
                ? SidebarSeriesImageFileName
                : button == _localVideosTabButton
                    ? SidebarLocalVideosImageFileName
                    : string.Empty;

    private void UpdateFavoritesViewMode()
    {
        var tvGuideReady = IsFavoriteTvGuideViewReady();
        var useEpgFavoritesView = _epgEnabled && !_compactFavoritesView && tvGuideReady && ActiveFavoritesTab == "Kanaler";
        var waitForTvGuide = _epgEnabled && ActiveFavoritesTab == "Kanaler" && !tvGuideReady;
        var showSimpleFavorites = !useEpgFavoritesView;
        _favoritesEpgHost.Visible = useEpgFavoritesView;
        _favoritesSimpleHost.Visible = showSimpleFavorites;
        if (showSimpleFavorites)
        {
            UpdateFavoritesSimpleListWidth();
        }
        SetBackButtonAvailable(_epgBackButton, _favoritesEpgHost.Visible && _epgHorizontalScroll.Value > 0);
        _epgForwardButton.Visible = _favoritesEpgHost.Visible;
        _epgWindowLabel.Text = _favoritesEpgHost.Visible ? _epgWindowLabel.Text : "Favoritter";
        if (waitForTvGuide)
        {
            _statusLabel.Text = "TV-Guide indlæses...";
        }
    }

    private void UpdateFavoritesListHeaderVisibility()
    {
        var header = _favoritesPrevPageButton.Parent;
        if (header is null)
        {
            return;
        }

        var showHeader = ActiveFavoritesTab == "Serier" && _favoriteSeriesNavigationLevel > 0;
        header.Visible = showHeader;
        if (header.Parent is TableLayoutPanel content && content.RowStyles.Count > 0)
        {
            content.RowStyles[0].Height = showHeader ? 48 : 0;
            content.PerformLayout();
        }
    }

    private bool IsFavoriteTvGuideViewReady()
    {
        return _epgLoadedFromUrl;
    }


    private async Task HandleTabChangedSafelyAsync()
    {
        try
        {
            await HandleTabChangedAsync();
        }
        catch (ObjectDisposedException ex)
        {
            Debug.WriteLine(ex);
        }
        catch (InvalidOperationException ex)
        {
            Debug.WriteLine(ex);
            _statusLabel.Text = "TV-Guide ikke klar";
            _favoritesEpgHost.Visible = false;
            _favoritesSimpleHost.Visible = false;
            EnsurePlaybackControlsVisible();
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            _statusLabel.Text = "TV-Guide ikke klar";
            _favoritesEpgHost.Visible = false;
            _favoritesSimpleHost.Visible = false;
            EnsurePlaybackControlsVisible();
        }
    }

    private static void SetSplitterDistanceSafely(SplitContainer splitContainer, int requestedDistance)
    {
        if (splitContainer.IsDisposed)
        {
            return;
        }

        var totalLength = splitContainer.Orientation == Orientation.Horizontal
            ? splitContainer.ClientSize.Height
            : splitContainer.ClientSize.Width;
        var maxDistance = totalLength - splitContainer.Panel2MinSize - splitContainer.SplitterWidth;
        if (maxDistance < splitContainer.Panel1MinSize)
        {
            return;
        }

        var safeDistance = Math.Max(splitContainer.Panel1MinSize, Math.Min(requestedDistance, maxDistance));
        try
        {
            splitContainer.SplitterDistance = safeDistance;
        }
        catch (InvalidOperationException ex)
        {
            Debug.WriteLine(ex);
        }
    }

    private async Task HandleTabChangedAsync()
    {
        UpdateTabButtonStates();
        if (_localPictureViewer.Visible || _localPictureViewer.Image is not null)
        {
            HideLocalPictureViewer();
        }
        _suppressPlaybackControlLayout = true;
        SuspendPlaybackControlRedraw();
        _layout.SuspendLayout();
        _videoHost.SuspendLayout();
        _playerControls.SuspendLayout();
        try
        {
            if (_tabs.SelectedTab?.Text == "Favoritter")
            {
                if (_searchBar is not null)
                {
                    _searchBar.Visible = true;
                }
                ConfigureFixedListWindowLayout();

                UpdateFavoritesViewMode();
                await RefreshFavoritesGridAsync();
            }
            else
            {
                if (_searchBar is not null)
                {
                    _searchBar.Visible = true;
                }
                _layout.Orientation = Orientation.Vertical;
                var fixedListWidth = GetFixedListPanelWidth();
                _layout.Panel1MinSize = fixedListWidth;
                _layout.Panel2MinSize = 420;
                _layout.IsSplitterFixed = true;
                _layout.FixedPanel = FixedPanel.Panel1;
                SetLayoutPanelContent(_layout.Panel1, _tabHost);
                SetLayoutPanelContent(_layout.Panel2, _videoHost);
                var maxLeft = _layout.Width - _layout.Panel2MinSize;
                if (maxLeft >= _layout.Panel1MinSize)
                {
                    var safeLeft = Math.Max(_layout.Panel1MinSize, Math.Min(fixedListWidth, maxLeft));
                    SetSplitterDistanceSafely(_layout, safeLeft);
                }
            }

            ApplySidebarHiddenState();
            ApplySearchFilter();
            UpdateTvGuideButtonVisibility();
        }
        finally
        {
            _playerControls.ResumeLayout(performLayout: false);
            _videoHost.ResumeLayout(performLayout: false);
            _layout.ResumeLayout(performLayout: false);
            _suppressPlaybackControlLayout = false;
            EnsurePlaybackControlsVisible();
            ApplyLocalPictureControlMode();
            RecenterPlaybackButtons();
            ResumePlaybackControlRedraw();
        }

        BeginInvokeIfReady(() =>
        {
            EnsurePlaybackControlsVisible();
            ApplyLocalPictureControlMode();
            RecenterPlaybackButtons();
        });
    }

    private void ConfigureFixedListWindowLayout()
    {
        _layout.Orientation = Orientation.Vertical;
        var fixedListWidth = GetFixedListPanelWidth();
        _layout.Panel1MinSize = fixedListWidth;
        _layout.Panel2MinSize = 420;
        _layout.IsSplitterFixed = true;
        _layout.FixedPanel = FixedPanel.Panel1;
        SetLayoutPanelContent(_layout.Panel1, _tabHost);
        SetLayoutPanelContent(_layout.Panel2, _videoHost);
        var maxLeft = _layout.Width - _layout.Panel2MinSize;
        if (maxLeft >= _layout.Panel1MinSize)
        {
            var safeLeft = Math.Max(_layout.Panel1MinSize, Math.Min(fixedListWidth, maxLeft));
            SetSplitterDistanceSafely(_layout, safeLeft);
        }
    }

    private static void SetLayoutPanelContent(Control panel, Control desiredControl)
    {
        if (ReferenceEquals(desiredControl.Parent, panel) && panel.Controls.Count == 1)
        {
            return;
        }

        panel.SuspendLayout();
        try
        {
            for (var i = panel.Controls.Count - 1; i >= 0; i--)
            {
                if (!ReferenceEquals(panel.Controls[i], desiredControl))
                {
                    panel.Controls.RemoveAt(i);
                }
            }

            if (!ReferenceEquals(desiredControl.Parent, panel))
            {
                desiredControl.Parent?.Controls.Remove(desiredControl);
                panel.Controls.Add(desiredControl);
            }
        }
        finally
        {
            panel.ResumeLayout(performLayout: true);
        }
    }

    private void ApplySearchFilter()
    {
        UpdateSearchPlaceholderText();
        var term = (_frontSearchBox.Text ?? string.Empty).Trim();
        var selectedTab = _tabs.SelectedTab?.Text;

        if (selectedTab == "Kanaler")
        {
            RefreshChannelsBrowser(term);
            return;
        }

        if (selectedTab == "Film")
        {
            RefreshMoviesBrowser(term);
            return;
        }

        if (selectedTab == "Serier")
        {
            RefreshSeriesBrowser(term);
            return;
        }

        if (selectedTab == "Lokale videoer")
        {
            RefreshLocalVideosBrowser(term);
            return;
        }

        if (selectedTab == "Favoritter")
        {
            RefreshFavoritesBrowser(term);
        }
    }

    private void RefreshFavoritesBrowser(string term)
    {
        if (string.IsNullOrWhiteSpace(term))
        {
            _ = RefreshFavoritesGridAsync(loadEpgDetails: false);
            return;
        }

        ResetFavoriteSeriesNavigation();
        var filteredFavorites = GetScopedFavorites()
            .Where(item => item.Name.Contains(term, StringComparison.OrdinalIgnoreCase))
            .ToList();

        UpdateFavoritesSimpleListItemHeight(filteredFavorites);
        BindList(_favoritesSimpleList, filteredFavorites);

        if (_favoritesGrid.Parent is not null)
        {
            _favoritesGrid.SuspendLayout();
            try
            {
                _favoritesGrid.Rows.Clear();
                foreach (var item in filteredFavorites)
                {
                    var row = _favoritesGrid.Rows[_favoritesGrid.Rows.Add(item.Name, string.Empty)];
                    row.Tag = item;
                }
            }
            finally
            {
                _favoritesGrid.ResumeLayout();
            }
        }
    }

    private void RefreshChannelsBrowser(string term)
    {
        var available = _allChannels
            .Where(x => string.IsNullOrWhiteSpace(x.CategoryId) || !_hiddenCategoryIds.Contains(x.CategoryId))
            .ToList();
        if (!string.IsNullOrWhiteSpace(term))
        {
            var filteredChannels = OrderPlaylistItemsForDisplay(available
                    .Where(x => x.Name.Contains(term, StringComparison.OrdinalIgnoreCase)))
                .ToList();
            BindPage(_channelsList, filteredChannels, ref _channelsPageIndex, _channelsPageLabel, _channelsPrevPageButton, _channelsNextPageButton);
            SetBackButtonAvailable(_channelsBackButton, _channelBrowserMode != BrowserMode.Root);
            return;
        }

        if (_channelBrowserMode == BrowserMode.Root)
        {
            const bool showSourceLabels = false;
            var groups = available
                .GroupBy(x => new
                {
                    Id = x.CategoryId ?? string.Empty,
                    Name = string.IsNullOrWhiteSpace(x.CategoryName) ? "Ukendt" : x.CategoryName!,
                    SourceKey = showSourceLabels ? x.SourceKey ?? string.Empty : string.Empty
                })
                .Select(g => new CategoryListItem(g.Key.Id, g.Key.Name, g.Count(), GetCategorySourceOrder(g), GetSourceLabelForSourceKey(g.Key.SourceKey), g.Key.SourceKey))
                .ToList();
            groups = OrderCategoriesForDisplay(groups).ToList();
            BindObjectPage(_channelsList, groups.Cast<object>().ToList(), ref _channelsPageIndex, _channelsPageLabel, _channelsPrevPageButton, _channelsNextPageButton);
            SetBackButtonAvailable(_channelsBackButton, false);
            return;
        }

        var items = OrderPlaylistItemsForDisplay(available
                .Where(x => (x.CategoryId ?? string.Empty) == (_activeChannelCategoryId ?? string.Empty)
                    && (string.IsNullOrWhiteSpace(_activeChannelCategorySourceKey)
                        || string.Equals(x.SourceKey, _activeChannelCategorySourceKey, StringComparison.OrdinalIgnoreCase))))
            .ToList();
        BindPage(_channelsList, items, ref _channelsPageIndex, _channelsPageLabel, _channelsPrevPageButton, _channelsNextPageButton);
        SetBackButtonAvailable(_channelsBackButton, true);
    }



    private void RefreshMoviesBrowser(string term)
    {
        var visibleMovies = _allMovies
            .Where(x => !IsHiddenByNamedCategory(x.Name, _hiddenMovieCategories, ExtractMovieCategory))
            .ToList();
        BindPage(_moviesList, Filter(visibleMovies, term), ref _moviesPageIndex, _moviesPageLabel, _moviesPrevPageButton, _moviesNextPageButton);
    }

    private string GetPlaylistListDisplayText(ListBox list, object? item)
    {
        if (item is not PlaylistItem playlistItem)
        {
            return item?.ToString() ?? string.Empty;
        }

        if ((ReferenceEquals(list, _moviesList) || ReferenceEquals(list, _seriesList))
            && ShouldShowMovieSeriesSourceLabels()
            && FindProfileForItem(playlistItem) is { } profile)
        {
            return $"{playlistItem.Name} [{profile.Name}]";
        }

        return playlistItem.Name;
    }

    private bool ShouldShowMovieSeriesSourceLabels()
    {
        return GetPlaylistProfiles()
            .Count(profile => profile.IncludeMovies || profile.IncludeSeries) > 1;
    }

    private string? GetSourceLabelForSourceKey(string? sourceKey)
    {
        if (string.IsNullOrWhiteSpace(sourceKey))
        {
            return null;
        }

        return GetPlaylistProfiles()
            .FirstOrDefault(profile => string.Equals(profile.SourceKey, sourceKey, StringComparison.OrdinalIgnoreCase))
            ?.Name;
    }


    private PlaylistProfile? FindProfileForItem(PlaylistItem item)
    {
        if (!string.IsNullOrWhiteSpace(item.Url) && _seriesProfileByUrl.TryGetValue(item.Url, out var profileByUrl))
        {
            return profileByUrl;
        }

        return GetPlaylistProfiles().FirstOrDefault(profile =>
            string.Equals(item.SourceKey, profile.SourceKey, StringComparison.OrdinalIgnoreCase))
            ?? GetPlaylistProfiles().FirstOrDefault(profile =>
                profile.SourceType == PlaylistSourceType.Xtream
                && !string.IsNullOrWhiteSpace(item.Url)
                && item.Url.StartsWith(profile.ServerUrl.Trim().TrimEnd('/'), StringComparison.OrdinalIgnoreCase))
            ?? GetPlaylistProfiles().FirstOrDefault(profile => profile.SourceType == PlaylistSourceType.Xtream);
    }

    private async Task LoadSelectedSeriesSeasonsAsync()
    {
        _seriesEpisodesBySeason.Clear();
        _activeSeriesSeason = null;

        if (_activeSeriesItem is null)
        {
            return;
        }

        var seriesProfile = FindProfileForItem(_activeSeriesItem);
        if (seriesProfile is null)
        {
            return;
        }

        var cacheKey = GetSeriesCacheKey(_activeSeriesItem);
        if (_seriesSeasonsCache.TryGetValue(cacheKey, out var cachedSeasons))
        {
            foreach (var pair in cachedSeasons.OrderBy(x => x.Key))
            {
                _seriesEpisodesBySeason[pair.Key] = pair.Value.ToList();
            }

            RefreshSeriesBrowser((_frontSearchBox.Text ?? string.Empty).Trim());
            return;
        }

        var seasons = await XtreamClient.ResolveSeriesSeasonsAsync(seriesProfile.ServerUrl, seriesProfile.Username, seriesProfile.Password, _activeSeriesItem);
        var seasonsCopy = new Dictionary<string, List<PlaylistItem>>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in seasons.OrderBy(x => x.Key))
        {
            var episodes = pair.Value
                .Select(episode => episode with { SourceKey = _activeSeriesItem.SourceKey })
                .ToList();
            _seriesEpisodesBySeason[pair.Key] = episodes;
            seasonsCopy[pair.Key] = episodes.ToList();
        }
        _seriesSeasonsCache[cacheKey] = seasonsCopy;
        RefreshSeriesBrowser((_frontSearchBox.Text ?? string.Empty).Trim());
    }

    private static string GetSeriesCacheKey(PlaylistItem series)
    {
        var sourcePrefix = series.SourceKey ?? string.Empty;
        var itemKey = !string.IsNullOrWhiteSpace(series.Url)
            ? series.Url
            : series.ItemId > 0
                ? series.ItemId.ToString(CultureInfo.InvariantCulture)
                : (series.Name ?? string.Empty);
        return $"{sourcePrefix}|{itemKey}";
    }

    private void RefreshSeriesEpisodes()
    {
        if (string.IsNullOrWhiteSpace(_activeSeriesSeason) || !_seriesEpisodesBySeason.TryGetValue(_activeSeriesSeason, out var episodes))
        {
            return;
        }

        var term = (_frontSearchBox.Text ?? string.Empty).Trim();
        var filtered = string.IsNullOrWhiteSpace(term)
            ? episodes
            : episodes.Where(x => x.Name.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        BindPage(_seriesList, filtered.OrderBy(x => x.Name).ToList(), ref _seriesPageIndex, _seriesPageLabel, _seriesPrevPageButton, _seriesNextPageButton);
        SetBackButtonAvailable(_seriesBackButton, true);
    }

    private void RefreshSeriesBrowser(string term)
    {
        if (_seriesBrowserMode == BrowserMode.Root || !string.IsNullOrWhiteSpace(term))
        {
            var visibleSeries = _allSeries
                .Where(x => !IsHiddenByNamedCategory(x.Name, _hiddenSeriesCategories, ExtractSeriesCategory))
                .ToList();
            BindPage(_seriesList, Filter(visibleSeries, term), ref _seriesPageIndex, _seriesPageLabel, _seriesPrevPageButton, _seriesNextPageButton);
            SetBackButtonAvailable(_seriesBackButton, _seriesBrowserMode != BrowserMode.Root);
            return;
        }

        if (_activeSeriesItem is not null && string.IsNullOrWhiteSpace(_activeSeriesSeason))
        {
            var seasons = _seriesEpisodesBySeason.Keys.OrderBy(x => x).ToList();
            if (!string.IsNullOrWhiteSpace(term))
            {
                seasons = seasons.Where(x => x.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
            }
            BindObjectPage(_seriesList, seasons.Cast<object>().ToList(), ref _seriesPageIndex, _seriesPageLabel, _seriesPrevPageButton, _seriesNextPageButton);
            SetBackButtonAvailable(_seriesBackButton, true);
            return;
        }

        RefreshSeriesEpisodes();
    }

    private async Task HandleChannelsListActionAsync()
    {
        if (_channelBrowserMode == BrowserMode.Root && _channelsList.SelectedItem is CategoryListItem category)
        {
            _channelsRootPageBeforeDrilldown = _channelsPageIndex;
            _activeChannelCategoryId = category.Id;
            _activeChannelCategorySourceKey = category.SourceKey;
            _channelBrowserMode = BrowserMode.Child;
            _channelsPageIndex = 0;
            RefreshChannelsBrowser((_frontSearchBox.Text ?? string.Empty).Trim());
            return;
        }

        if (_channelsList.SelectedItem is PlaylistItem)
        {
            await PlaySelectedAsync();
        }
    }

    private async Task HandleSeriesListActionAsync()
    {
        var searchTerm = (_frontSearchBox.Text ?? string.Empty).Trim();
        if ((_seriesBrowserMode == BrowserMode.Root || !string.IsNullOrWhiteSpace(searchTerm))
            && _seriesList.SelectedItem is PlaylistItem series
            && string.IsNullOrWhiteSpace(series.Url))
        {
            _seriesRootPageBeforeDrilldown = _seriesPageIndex;
            _seriesSearchTermBeforeDrilldown = searchTerm;
            _activeSeriesItem = series;
            _activeSeriesSeason = null;
            _seriesBrowserMode = BrowserMode.Child;
            _seriesPageIndex = 0;
            ClearSearchAndApplyFilter();
            await LoadSelectedSeriesSeasonsAsync();
            return;
        }

        if (_seriesBrowserMode == BrowserMode.Child && _activeSeriesItem is not null && string.IsNullOrWhiteSpace(_activeSeriesSeason) && _seriesList.SelectedItem is string season)
        {
            _seriesSeasonsPageBeforeDrilldown = _seriesPageIndex;
            _activeSeriesSeason = season;
            _seriesPageIndex = 0;
            RefreshSeriesEpisodes();
            return;
        }

        if (_seriesList.SelectedItem is PlaylistItem)
        {
            await PlaySelectedAsync();
        }
    }



    private void NavigateChannelsBack()
    {
        _channelBrowserMode = BrowserMode.Root;
        _activeChannelCategoryId = null;
        _activeChannelCategorySourceKey = null;
        _channelsPageIndex = _channelsRootPageBeforeDrilldown;
        RefreshChannelsBrowser((_frontSearchBox.Text ?? string.Empty).Trim());
    }

    private void ResetChannelsToRoot()
    {
        _channelBrowserMode = BrowserMode.Root;
        _activeChannelCategoryId = null;
        _activeChannelCategorySourceKey = null;
        _channelsPageIndex = 0;
        _channelsRootPageBeforeDrilldown = 0;
        RefreshChannelsBrowser((_frontSearchBox.Text ?? string.Empty).Trim());
    }

    private void NavigateSeriesBack()
    {
        if (!string.IsNullOrWhiteSpace(_activeSeriesSeason))
        {
            _activeSeriesSeason = null;
            _seriesPageIndex = _seriesSeasonsPageBeforeDrilldown;
            RefreshSeriesBrowser((_frontSearchBox.Text ?? string.Empty).Trim());
            return;
        }

        _seriesBrowserMode = BrowserMode.Root;
        _activeSeriesItem = null;
        _seriesEpisodesBySeason.Clear();
        _seriesPageIndex = _seriesRootPageBeforeDrilldown;
        var restoredSearchTerm = _seriesSearchTermBeforeDrilldown ?? string.Empty;
        _seriesSearchTermBeforeDrilldown = null;
        _searchDebounceTimer.Stop();
        _frontSearchBox.Text = restoredSearchTerm;
        RefreshSeriesBrowser(restoredSearchTerm);
    }

    private void ResetMoviesToRoot()
    {
        _moviesPageIndex = 0;
        RefreshMoviesBrowser((_frontSearchBox.Text ?? string.Empty).Trim());
    }

    private void ResetSeriesToRoot()
    {
        _seriesBrowserMode = BrowserMode.Root;
        _activeSeriesItem = null;
        _activeSeriesSeason = null;
        _seriesEpisodesBySeason.Clear();
        _seriesPageIndex = 0;
        _seriesRootPageBeforeDrilldown = 0;
        _seriesSeasonsPageBeforeDrilldown = 0;
        _seriesSearchTermBeforeDrilldown = null;
        RefreshSeriesBrowser((_frontSearchBox.Text ?? string.Empty).Trim());
    }

    private void UpdateListSplitWidth(ListBox list)
    {
        SplitContainer? split = null;
        var min = 130;
        var max = 620;
        ListBox? pairedRightList = null;
        var rightMin = 180;
        var rightPadding = 48;

        if (ReferenceEquals(list, _channelCategoriesList))
        {
            split = _channelsTabSplit;
            pairedRightList = _channelsList;
            rightMin = 220;
        }
        else if (ReferenceEquals(list, _seriesList))
        {
            split = _seriesTabSplit2;
        }
        else if (ReferenceEquals(list, _seriesSeasonsList))
        {
            split = _seriesTabSplit3;
            min = 100;
            max = 520;
            pairedRightList = _seriesEpisodesList;
            rightMin = 180;
        }

        if (split is null || list.Items.Count == 0)
        {
            return;
        }

        var longest = MeasureListTextWidth(list);
        var target = Math.Max(min, Math.Min(max, longest + 40));

        if (pairedRightList is not null)
        {
            var rightDesired = Math.Max(rightMin, MeasureListTextWidth(pairedRightList) + rightPadding);
            var totalWidth = Math.Max(0, split.ClientSize.Width);
            if (totalWidth > 0)
            {
                var maxLeftByRight = Math.Max(min, totalWidth - rightDesired);
                target = Math.Min(target, maxLeftByRight);
                target = Math.Max(min, target);
            }
        }

        var maxLeftAllowed = split.Width - split.Panel2MinSize - split.SplitterWidth;
        if (maxLeftAllowed < split.Panel1MinSize)
        {
            return;
        }

        target = Math.Min(target, maxLeftAllowed);
        target = Math.Max(split.Panel1MinSize, target);
        split.SplitterDistance = target;
    }

    private static IReadOnlyList<PlaylistItem> Filter(IReadOnlyList<PlaylistItem> source, string term)
    {
        if (string.IsNullOrWhiteSpace(term))
        {
            return source;
        }

        return source.Where(x => x.Name.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    private void ChangePage(string tab, int delta)
    {
        switch (tab)
        {
            case "Kanaler":
                _channelsPageIndex = Math.Max(0, _channelsPageIndex + delta);
                break;
            case "Film":
                _moviesPageIndex = Math.Max(0, _moviesPageIndex + delta);
                break;
            case "Serier":
                _seriesPageIndex = Math.Max(0, _seriesPageIndex + delta);
                break;
            case "Favoritter":
                _favoritesPageIndex = Math.Max(0, _favoritesPageIndex + delta);
                break;
        }

        ApplySearchFilter();
    }

    private void BindPage(ListBox list, IReadOnlyList<PlaylistItem> items, ref int pageIndex, Label pageLabel, Button prevButton, Button nextButton)
    {
        if (_simpleMode)
        {
            pageIndex = 0;
            HidePageHeader(pageLabel, prevButton, nextButton);
            BindList(list, items);
            return;
        }

        var pageItems = GetPage(items, ref pageIndex, out var totalPages);
        UpdatePageHeader(pageIndex, totalPages, pageLabel, prevButton, nextButton);
        BindList(list, pageItems);
    }

    private void BindObjectPage(ListBox list, IReadOnlyList<object> items, ref int pageIndex, Label pageLabel, Button prevButton, Button nextButton)
    {
        if (_simpleMode)
        {
            pageIndex = 0;
            HidePageHeader(pageLabel, prevButton, nextButton);
            BindObjectList(list, items);
            return;
        }

        var pageItems = GetPage(items, ref pageIndex, out var totalPages);
        UpdatePageHeader(pageIndex, totalPages, pageLabel, prevButton, nextButton);
        BindObjectList(list, pageItems);
    }

    private void HidePageHeader(Label pageLabel, Button prevButton, Button nextButton)
    {
        pageLabel.Visible = false;
        prevButton.Visible = false;
        nextButton.Visible = false;
        pageLabel.Size = Size.Empty;
        prevButton.Size = Size.Empty;
        nextButton.Size = Size.Empty;
        if (pageLabel.Parent is Control header)
        {
            header.Visible = false;
            header.Size = Size.Empty;
        }

        prevButton.FindForm()?.PerformLayout();
    }

    private void HideAllPageHeaders()
    {
        HidePageHeader(_channelsPageLabel, _channelsPrevPageButton, _channelsNextPageButton);
        HidePageHeader(_moviesPageLabel, _moviesPrevPageButton, _moviesNextPageButton);
        HidePageHeader(_seriesPageLabel, _seriesPrevPageButton, _seriesNextPageButton);
        HidePageHeader(_favoritesPageLabel, _favoritesPrevPageButton, _favoritesNextPageButton);
    }

    private void UpdatePageHeader(int pageIndex, int totalPages, Label pageLabel, Button prevButton, Button nextButton)
    {
        if (pageLabel.Parent is Control header)
        {
            header.Visible = true;
        }

        pageLabel.Visible = true;
        prevButton.Visible = true;
        nextButton.Visible = true;
        pageLabel.Text = FormatPageLabel(pageIndex + 1, totalPages);
        prevButton.Enabled = pageIndex > 0;
        nextButton.Enabled = pageIndex < totalPages - 1;
        prevButton.FindForm()?.PerformLayout();
    }

    private string FormatPageLabel(int currentPage, int totalPages)
    {
        return IsEnglish ? $"Page {currentPage}/{totalPages}" : $"Side {currentPage}/{totalPages}";
    }

    private static IReadOnlyList<T> GetPage<T>(IReadOnlyList<T> source, ref int pageIndex, out int totalPages)
    {
        totalPages = Math.Max(1, (int)Math.Ceiling(source.Count / (double)PageSize));
        pageIndex = Math.Max(0, Math.Min(pageIndex, totalPages - 1));
        var skip = pageIndex * PageSize;
        return source.Skip(skip).Take(PageSize).ToList();
    }

    private void BindList(ListBox list, IReadOnlyList<PlaylistItem> items)
    {
        if (ReferenceEquals(list, _favoritesSimpleList) && ListPlaylistItemsMatch(list, items))
        {
            return;
        }

        var previousTopIndex = GetSafeTopIndex(list);
        var previousSelectedItem = list.SelectedItem;
        list.BeginUpdate();
        try
        {
            list.Items.Clear();
            foreach (var item in items)
            {
                list.Items.Add(item);
            }
        }
        finally
        {
            list.EndUpdate();
        }

        RestoreListPosition(list, previousTopIndex, previousSelectedItem);
        InvalidateListWidthCache(list);
        UpdateListHorizontalExtent(list);
        list.Invalidate();
    }

    private static bool ListPlaylistItemsMatch(ListBox list, IReadOnlyList<PlaylistItem> items)
    {
        if (list.Items.Count != items.Count)
        {
            return false;
        }

        for (var i = 0; i < items.Count; i++)
        {
            if (list.Items[i] is not PlaylistItem existing || existing != items[i])
            {
                return false;
            }
        }

        return true;
    }

    private void BindObjectList(ListBox list, IReadOnlyList<object> items)
    {
        var previousTopIndex = GetSafeTopIndex(list);
        var previousSelectedItem = list.SelectedItem;
        list.BeginUpdate();
        try
        {
            list.Items.Clear();
            foreach (var item in items)
            {
                list.Items.Add(item);
            }
        }
        finally
        {
            list.EndUpdate();
        }

        RestoreListPosition(list, previousTopIndex, previousSelectedItem);
        InvalidateListWidthCache(list);
        UpdateListHorizontalExtent(list);
        list.Invalidate();
    }

    private static int GetSafeTopIndex(ListBox list)
    {
        return list.Items.Count == 0 ? 0 : Math.Max(0, list.TopIndex);
    }

    private static void RestoreListPosition(ListBox list, int previousTopIndex, object? previousSelectedItem)
    {
        if (previousSelectedItem is not null)
        {
            var selectedIndex = list.Items.IndexOf(previousSelectedItem);
            if (selectedIndex >= 0)
            {
                list.SelectedIndex = selectedIndex;
            }
        }

        if (list.Items.Count > 0)
        {
            list.TopIndex = Math.Max(0, Math.Min(previousTopIndex, list.Items.Count - 1));
        }
    }

    private void UpdateListHorizontalExtent(ListBox list)
    {
        if (ReferenceEquals(list, _favoritesSimpleList))
        {
            list.HorizontalScrollbar = false;
            list.HorizontalExtent = 0;
            UpdateFavoritesSimpleListWidth();
            return;
        }

        list.HorizontalScrollbar = false;
        list.HorizontalExtent = 0;
    }

    private void UpdateFavoritesSimpleListWidth()
    {
        _favoritesSimpleList.HorizontalScrollbar = false;
        _favoritesSimpleList.HorizontalExtent = 0;

        if (_tabs.SelectedTab?.Text != "Favoritter" || _epgEnabled || !_favoritesSimpleHost.Visible || _layout.Orientation != Orientation.Vertical)
        {
            return;
        }

        var desiredWidth = GetFixedListPanelWidth();
        var maxWidth = _layout.Width - _layout.Panel2MinSize - _layout.SplitterWidth;
        if (maxWidth <= 0)
        {
            return;
        }

        var targetWidth = Math.Max(1, Math.Min(desiredWidth, maxWidth));
        _layout.Panel1MinSize = targetWidth;
        SetSplitterDistanceSafely(_layout, targetWidth);
    }

    private int MeasureListTextWidth(ListBox list)
    {
        if (_listWidthCache.TryGetValue(list, out var cached) && cached.Count == list.Items.Count)
        {
            return cached.Width;
        }

        var longest = 0;
        foreach (var item in list.Items)
        {
            var width = MeasureListItemTextWidth(list, item);
            longest = Math.Max(longest, width);
        }

        _listWidthCache[list] = (list.Items.Count, longest);
        return longest;
    }


    private int MeasureListItemTextWidth(ListBox list, object? item)
    {
        if (ReferenceEquals(list, _favoritesSimpleList) && item is PlaylistItem favorite)
        {
            return MeasureFavoriteListItemTextWidth(favorite, list.Font);
        }

        var displayText = GetPlaylistListDisplayText(list, item);
        if (TrySplitTrailingBracketLabel(displayText, out var title, out var sourceLabel))
        {
            using var sourceFont = new Font(list.Font.FontFamily, 9f, FontStyle.Regular);
            return TextRenderer.MeasureText(title, list.Font).Width + TextRenderer.MeasureText(sourceLabel, sourceFont).Width + 4;
        }

        return TextRenderer.MeasureText(displayText, list.Font).Width;
    }

    private int MeasureFavoriteListItemTextWidth(PlaylistItem favorite, Font baseFont)
    {
        var imageWidth = HasFavoriteChannelImage(favorite) ? FavoriteChannelImageSize + FavoriteChannelImageMargin : 0;
        var nameWidth = TextRenderer.MeasureText(favorite.Name, baseFont).Width + imageWidth;
        if (!_showCurrentProgramInFavorites)
        {
            return _simpleMode
                ? nameWidth
                : nameWidth + FavoritePlayButtonWidth + (FavoritePlayButtonHorizontalMargin * 2);
        }

        var programInfo = GetCachedFavoriteProgramInfo(favorite);
        if (programInfo.IsEmpty)
        {
            return _simpleMode
                ? nameWidth
                : nameWidth + FavoritePlayButtonWidth + (FavoritePlayButtonHorizontalMargin * 2);
        }

        using var labelFont = new Font(baseFont.FontFamily, baseFont.Size * 0.8f, FontStyle.Bold);
        using var programFont = new Font(baseFont.FontFamily, baseFont.Size * 0.8f, baseFont.Style | FontStyle.Italic);
        var nowWidth = MeasureFavoriteProgramLineWidth("Nu:", programInfo.CurrentTitle, labelFont, programFont);
        var nextWidth = MeasureFavoriteProgramLineWidth("Næste:", programInfo.NextTitle, labelFont, programFont);
        var programWidth = Math.Max(nowWidth, nextWidth);
        return _simpleMode
            ? nameWidth + programWidth
            : nameWidth + programWidth + FavoritePlayButtonWidth + (FavoritePlayButtonHorizontalMargin * 2);
    }

    private static int MeasureFavoriteProgramLineWidth(string label, string title, Font labelFont, Font programFont)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return 0;
        }

        return TextRenderer.MeasureText($" {label} ", labelFont).Width
            + TextRenderer.MeasureText(title, programFont).Width;
    }

    private void InvalidateListWidthCache(ListBox list)
    {
        _listWidthCache.Remove(list);
    }

    private PlaylistItem? GetSelectedItem()
    {
        return _tabs.SelectedTab?.Text switch
        {
            "Kanaler" => _channelsList.SelectedItem as PlaylistItem,
            "Film" => _moviesList.SelectedItem as PlaylistItem,
            "Serier" => _seriesList.SelectedItem as PlaylistItem,
            "Favoritter" => _epgEnabled && ActiveFavoritesTab == "Kanaler"
                ? _selectedFavoriteTimelineItem ?? _favoritesGrid.CurrentRow?.Tag as PlaylistItem
                : _favoritesSimpleList.SelectedItem as PlaylistItem,
            _ => null
        };
    }

    private async Task PlaySelectedAsync()
    {
        var selected = GetSelectedItem();
        if (selected is null)
        {
            return;
        }

        await PlaySelectionAsync(selected);
    }

    private async Task HandleFavoritesSimpleListActionAsync()
    {
        if (ActiveFavoritesTab != "Serier")
        {
            if (_favoritesSimpleList.SelectedItem is PlaylistItem favorite)
            {
                await PlayFavoriteAsync(favorite);
            }
            return;
        }

        if (_favoriteSeriesNavigationLevel == 0 && _favoritesSimpleList.SelectedItem is PlaylistItem favoriteSeries)
        {
            await OpenFavoriteSeriesSeasonsAsync(favoriteSeries);
            return;
        }

        if (_favoriteSeriesNavigationLevel == 1 && _favoritesSimpleList.SelectedItem is FavoriteSeasonListItem season)
        {
            _activeFavoriteSeriesSeason = season.Key;
            _favoriteSeriesNavigationLevel = 2;
            _favoritesPageIndex = 0;
            RefreshFavoriteSeriesNavigationList();
            return;
        }

        if (_favoritesSimpleList.SelectedItem is PlaylistItem episode)
        {
            await PlayFavoriteAsync(episode);
        }
    }

    private async Task OpenFavoriteSeriesSeasonsAsync(PlaylistItem favoriteSeries)
    {
        var profile = FindProfileForItem(favoriteSeries);
        if (profile is null)
        {
            return;
        }

        _activeFavoriteSeriesItem = favoriteSeries;
        _activeFavoriteSeriesSeason = null;
        _favoriteSeriesNavigationLevel = 1;
        _favoritesPageIndex = 0;
        _favoriteSeriesEpisodesBySeason.Clear();

        var cacheKey = GetSeriesCacheKey(favoriteSeries);
        if (!_seriesSeasonsCache.TryGetValue(cacheKey, out var seasons))
        {
            var resolvedSeasons = await XtreamClient.ResolveSeriesSeasonsAsync(profile.ServerUrl, profile.Username, profile.Password, favoriteSeries);
            seasons = resolvedSeasons.ToDictionary(pair => pair.Key, pair => pair.Value.ToList(), StringComparer.OrdinalIgnoreCase);
            _seriesSeasonsCache[cacheKey] = seasons;
        }

        foreach (var pair in seasons.OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase))
        {
            _favoriteSeriesEpisodesBySeason[pair.Key] = pair.Value.ToList();
        }

        RefreshFavoriteSeriesNavigationList();
    }

    private void RefreshFavoriteSeriesNavigationList()
    {
        SetBackButtonAvailable(_favoritesSeriesBackButton, ActiveFavoritesTab == "Serier" && _favoriteSeriesNavigationLevel > 0);
        UpdateFavoritesListHeaderVisibility();
        UpdateFavoritesSimpleContextMenuState();
        if (_favoriteSeriesNavigationLevel == 1)
        {
            UpdateFavoritesSimpleListItemHeight([]);
            var seasons = _favoriteSeriesEpisodesBySeason.Keys
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                .Select(key => new FavoriteSeasonListItem(key, FormatFavoriteSeasonName(key)))
                .Cast<object>()
                .ToList();
            BindObjectList(_favoritesSimpleList, seasons);
            return;
        }

        if (_favoriteSeriesNavigationLevel == 2
            && !string.IsNullOrWhiteSpace(_activeFavoriteSeriesSeason)
            && _favoriteSeriesEpisodesBySeason.TryGetValue(_activeFavoriteSeriesSeason, out var episodes))
        {
            var favoriteEpisodes = episodes
                .OrderBy(episode => episode.Name, StringComparer.OrdinalIgnoreCase)
                .Select(episode => CreateFavoriteFromSelection(episode))
                .ToList();
            UpdateFavoritesSimpleListItemHeight(favoriteEpisodes);
            BindList(_favoritesSimpleList, favoriteEpisodes);
            return;
        }

        ResetFavoriteSeriesNavigation();
        UpdateFavoritesSimpleListItemHeight(GetScopedFavorites().ToList());
        UpdateFavoritesSimpleContextMenuState();
        BindList(_favoritesSimpleList, GetScopedFavorites().ToList());
    }

    private void NavigateFavoriteSeriesBack()
    {
        if (_favoriteSeriesNavigationLevel == 2)
        {
            _activeFavoriteSeriesSeason = null;
            _favoriteSeriesNavigationLevel = 1;
            _favoritesPageIndex = 0;
            RefreshFavoriteSeriesNavigationList();
            return;
        }

        ResetFavoriteSeriesNavigation();
        var scopedFavorites = GetScopedFavorites().ToList();
        UpdateFavoritesSimpleListItemHeight(scopedFavorites);
        UpdateFavoritesSimpleContextMenuState();
        BindList(_favoritesSimpleList, scopedFavorites);
    }

    private void ResetFavoriteSeriesNavigation()
    {
        _favoriteSeriesNavigationLevel = 0;
        _favoritesPageIndex = 0;
        _activeFavoriteSeriesItem = null;
        _activeFavoriteSeriesSeason = null;
        _favoriteSeriesEpisodesBySeason.Clear();
        SetBackButtonAvailable(_favoritesSeriesBackButton, false);
        UpdateFavoritesSimpleContextMenuState();
    }

    private void UpdateFavoritesSimpleContextMenuState()
    {
        _favoritesSimpleList.ContextMenuStrip = _favoriteTimelineContextMenu;
    }

    private bool ShouldShowFavoritesSimpleContextMenu()
    {
        return _favoritesSimpleList.SelectedItem is PlaylistItem;
    }

    private async Task PlayFavoriteAsync(PlaylistItem favorite)
    {
        SelectFavoriteTimelineItem(favorite);
        _pendingFavoritePlayback = true;
        try
        {
            await PlaySelectionAsync(favorite);
        }
        finally
        {
            _pendingFavoritePlayback = false;
        }
    }

    private async Task PlaySelectionAsync(PlaylistItem selected)
    {
        var profile = FindProfileForItem(selected);
        if (profile is null && selected.ItemType == PlaylistItemType.Series && string.IsNullOrWhiteSpace(selected.Url))
        {
            return;
        }

        var playable = selected;
        if (selected.ItemType == PlaylistItemType.Series && string.IsNullOrWhiteSpace(selected.Url))
        {
            var episodes = await XtreamClient.ResolveSeriesEpisodesAsync(profile!.ServerUrl, profile.Username, profile.Password, selected);
            if (episodes.Count == 0)
            {
                ShowAppMessage("Kunne ikke finde episode til serien.");
                return;
            }

            playable = SelectSeriesEpisode(episodes, "Vælg episode til afspilning", "Afspil episode", false, DownloadItemAsync);
            if (playable is null)
            {
                return;
            }
        }

        try
        {
            await PlayItemAsync(playable);
        }
        catch (Exception ex)
        {
            ShowAppMessage($"Afspilning fejlede.\n\n{ex.Message}");
        }
    }

    private async Task PlayItemAsync(PlaylistItem playable)
    {
        if (GetActiveRecordingCount() > 0
            && _currentPlayingItem is not null
            && !string.Equals(_currentPlayingItem.Url, playable.Url, StringComparison.OrdinalIgnoreCase))
        {
            var result = ShowDarkTwoOptionDialog(
                "Optagelse i gang",
                RecordingPlaybackChangeMessage,
                "Fortsæt",
                "Annuller");
            if (result != DialogResult.OK)
            {
                return;
            }

            StopAllActiveRecordings("Optagelse stoppet, fordi der blev skiftet kanal eller video.");
        }

        _suppressPlaybackControlLayout = true;
        SuspendPlaybackControlRedraw();
        _playerControls.SuspendLayout();
        _playbackButtonsContainer.SuspendLayout();
        try
        {
            SuppressLiveAutoRestart();
            using var media = CreatePlaybackMedia(playable.Url, playable.Name);
            ConfigureVideoFitMode();
            _livePlaybackBehindLiveEdge = false;
            _mutedForInstantPause = false;
            _isSeekableContent = playable.ItemType is PlaylistItemType.Movie or PlaylistItemType.Series;
            _progressSlider.Visible = _isSeekableContent;
            _progressLabel.Visible = _isSeekableContent;
            _progressRow.Visible = _isSeekableContent;
            _progressSlider.Value = 0;
            _progressLabel.Text = "00:00 / 00:00";
            ApplyVolumeState();
            CloseSportsStreamBrowser();
            HideCastImage();
            HideStartupScreenImage();
            HideLocalPictureViewer();
            PrepareVideoSurfaceForImmediatePlayback();
            var started = _mediaPlayer.Play(media);
            if (!started)
            {
                await Task.Delay(180);
                started = _mediaPlayer.Play(media);
            }

            if (!started)
            {
                throw new InvalidOperationException("Afspilleren kunne ikke starte streamen.");
            }
            BeginInvoke(() => ApplyVolumeState());
            _currentPlayingItem = playable;
            _currentPlaybackFromFavorites = _pendingFavoritePlayback || IsFavorite(playable);
            _pendingFavoritePlayback = false;
            _lastPlayableItem = playable;
            _stopRequestedByUser = false;
            UpdateVlcButtonState();
            UpdateTvGuideButtonVisibility();
            UpdateRecordingUi();
            UpdatePlaybackControlVisibility();
            RestorePlaybackStatus();
            _channelsList.Invalidate();
            _favoritesSimpleList.Invalidate();
            SaveState();
        }
        finally
        {
            _playbackButtonsContainer.ResumeLayout(performLayout: true);
            _playerControls.ResumeLayout(performLayout: true);
            _suppressPlaybackControlLayout = false;
            EnsurePlaybackControlsVisible();
            ResumePlaybackControlRedraw();
        }
    }

    private void PrepareVideoSurfaceForImmediatePlayback()
    {
        _videoSurfacePanel.Visible = true;
        _videoView.Visible = true;
        _videoView.BringToFront();
        UpdateNormalVideoSurfaceBounds();
        _videoView.Invalidate();
        _videoSurfacePanel.Invalidate();
    }

    private void AddSelectedToFavorites()
    {
        AddSelectedToChannelFavoriteList(_activeChannelFavoriteList);
    }

    private void AddSelectedToChannelFavoriteList(int listIndex)
    {
        var selected = GetSelectedItem();
        if (selected is null)
        {
            return;
        }

        if (IsFavoriteInChannelList(selected, listIndex))
        {
            return;
        }

        _favorites.Add(CreateFavoriteFromSelection(selected, listIndex));
        _ = RefreshFavoritesGridAsync();
        SaveState();
    }

    private void ToggleSelectedFavorite()
    {
        var selected = GetSelectedItem();
        if (selected is null)
        {
            return;
        }

        if (IsFavorite(selected))
        {
            _favorites.RemoveAll(x => IsSamePlaylistItem(x, selected)
                && (!IsChannelFavorite(selected) || x.FavoriteListIndex == _activeChannelFavoriteList));
        }
        else
        {
            _favorites.Add(CreateFavoriteFromSelection(selected));
        }

        _ = RefreshFavoritesGridAsync();
        SaveState();
    }

    private void AddSelectedChannelCategoryToFavorites()
    {
        AddSelectedChannelCategoryToFavorites(_activeChannelFavoriteList);
    }

    private void AddSelectedChannelCategoryToFavorites(int listIndex)
    {
        if (_channelsList.SelectedItem is CategoryListItem selectedCategory)
        {
            AddItemsToFavorites(GetChannelsForCategory(selectedCategory), listIndex);
        }
    }

    private void AddSelectedMovieCategoryToFavorites()
    {
        if (_moviesList.SelectedItem is PlaylistItem selectedMovie)
        {
            var category = ExtractMovieCategory(selectedMovie.Name);
            if (!string.IsNullOrWhiteSpace(category))
            {
                AddItemsToFavorites(GetMoviesForCategory(category));
            }
        }
    }

    private void AddSelectedSeriesCategoryToFavorites()
    {
        if (_seriesList.SelectedItem is PlaylistItem selectedSeries)
        {
            var category = ExtractSeriesCategory(selectedSeries.Name);
            if (!string.IsNullOrWhiteSpace(category))
            {
                AddItemsToFavorites(GetSeriesForCategory(category));
            }
        }
    }

    private void AddSelectedSeriesContextToFavorites()
    {
        if (_seriesList.SelectedItem is string selectedSeason)
        {
            if (_seriesEpisodesBySeason.TryGetValue(selectedSeason, out var seasonEpisodes))
            {
                AddItemsToFavorites(seasonEpisodes);
            }

            return;
        }

        if (_seriesList.SelectedItem is PlaylistItem selectedSeries && !IsFavorite(selectedSeries))
        {
            _favorites.Add(CreateFavoriteFromSelection(selectedSeries));
            _ = RefreshFavoritesGridAsync();
            SaveState();
        }
    }

    private IEnumerable<PlaylistItem> GetChannelsForCategory(CategoryListItem category)
    {
        return OrderPlaylistItemsForDisplay(_allChannels
            .Where(x => string.Equals(x.CategoryId ?? string.Empty, category.Id, StringComparison.OrdinalIgnoreCase)
                && (string.IsNullOrWhiteSpace(category.SourceKey)
                    || string.Equals(x.SourceKey, category.SourceKey, StringComparison.OrdinalIgnoreCase))));
    }

    private IEnumerable<PlaylistItem> GetMoviesForCategory(string category)
    {
        return _allMovies
            .Where(x => string.Equals(ExtractMovieCategory(x.Name), category, StringComparison.OrdinalIgnoreCase))
            .Where(x => !IsHiddenByNamedCategory(x.Name, _hiddenMovieCategories, ExtractMovieCategory))
            .OrderBy(x => x.Name);
    }

    private IEnumerable<PlaylistItem> GetSeriesForCategory(string category)
    {
        return _allSeries
            .Where(x => string.Equals(ExtractSeriesCategory(x.Name), category, StringComparison.OrdinalIgnoreCase))
            .Where(x => !IsHiddenByNamedCategory(x.Name, _hiddenSeriesCategories, ExtractSeriesCategory))
            .OrderBy(x => x.Name);
    }

    private void AddItemsToFavorites(IEnumerable<PlaylistItem> items)
    {
        var addedAny = false;
        foreach (var item in items)
        {
            if (_favorites.Any(x => IsSamePlaylistItem(x, item)))
            {
                continue;
            }

            _favorites.Add(CreateFavoriteFromSelection(item));
            addedAny = true;
        }

        if (!addedAny)
        {
            return;
        }

        _ = RefreshFavoritesGridAsync();
        SaveState();
    }

    private void AddItemsToFavorites(IEnumerable<PlaylistItem> items, int listIndex)
    {
        var addedAny = false;
        foreach (var item in items)
        {
            var alreadyFavorite = IsChannelFavorite(item)
                ? IsFavoriteInChannelList(item, listIndex)
                : _favorites.Any(x => IsSamePlaylistItem(x, item));
            if (alreadyFavorite)
            {
                continue;
            }

            _favorites.Add(CreateFavoriteFromSelection(item, listIndex));
            addedAny = true;
        }

        if (!addedAny)
        {
            return;
        }

        _ = RefreshFavoritesGridAsync();
        SaveState();
    }

    private bool IsFavorite(PlaylistItem item)
    {
        return IsChannelFavorite(item)
            ? IsFavoriteInChannelList(item, _activeChannelFavoriteList)
            : _favorites.Any(x => IsSamePlaylistItem(x, item));
    }

    private bool IsFavoriteInChannelList(PlaylistItem item, int listIndex)
    {
        return _favorites.Any(x => IsChannelFavorite(x) && x.FavoriteListIndex == listIndex && IsSamePlaylistItem(x, item));
    }

    private PlaylistItem CreateFavoriteFromSelection(PlaylistItem selected)
    {
        return CreateFavoriteFromSelection(selected, _activeChannelFavoriteList);
    }

    private PlaylistItem CreateFavoriteFromSelection(PlaylistItem selected, int listIndex)
    {
        var originalName = GetOriginalFavoriteName(selected);
        return selected with
        {
            Name = GetFavoriteDisplayName(selected, originalName),
            OriginalName = originalName,
            FavoriteListIndex = IsChannelFavorite(selected) ? Math.Clamp(listIndex, 1, 3) : 1
        };
    }

    private string GetFavoriteDisplayName(PlaylistItem selected, string originalName)
    {
        return selected.ItemType switch
        {
            PlaylistItemType.Movie => CleanMovieOrSeriesTitle(originalName),
            PlaylistItemType.Series when string.IsNullOrWhiteSpace(selected.Url) => CleanMovieOrSeriesTitle(originalName),
            PlaylistItemType.Series => CleanEpisodeFavoriteTitle(originalName),
            _ => selected.Name
        };
    }

    private static string CleanMovieOrSeriesTitle(string name)
    {
        var cleaned = RemoveLeadingCountryPrefix(name);
        cleaned = Regex.Replace(cleaned, @"\s*\((?:19|20)\d{2}(?:\s*[-–]\s*(?:19|20)?\d{2})?\)\s*", " ");
        cleaned = Regex.Replace(cleaned, @"\s*\[(?:19|20)\d{2}(?:\s*[-–]\s*(?:19|20)?\d{2})?\]\s*", " ");
        cleaned = Regex.Replace(cleaned, @"\s+", " ").Trim(' ', '-', '–');
        return string.IsNullOrWhiteSpace(cleaned) ? name.Trim() : cleaned;
    }

    private static string CleanEpisodeFavoriteTitle(string name)
    {
        var cleaned = RemoveLeadingCountryPrefix(name);
        var match = Regex.Match(cleaned, @"^(?<series>.*?)\s*[-–:]?\s*(?<episode>S\d{1,2}E\d{1,3})\s*(?:[-–:]\s*(?<title>.*))?$", RegexOptions.IgnoreCase);
        if (!match.Success)
        {
            return cleaned.Trim();
        }

        var series = CleanMovieOrSeriesTitle(match.Groups["series"].Value);
        var episode = match.Groups["episode"].Value.ToUpperInvariant();
        var title = match.Groups["title"].Value.Trim();
        return string.IsNullOrWhiteSpace(title)
            ? $"{series} - {episode}"
            : $"{series} - {episode} - {title}";
    }

    private static string RemoveLeadingCountryPrefix(string name)
    {
        var cleaned = name.Trim();
        cleaned = Regex.Replace(cleaned, @"^[A-ZÆØÅ]{2,3}\s*[-–:]\s*", "", RegexOptions.IgnoreCase).Trim();
        return cleaned;
    }

    private static string FormatFavoriteSeasonName(string seasonKey)
    {
        var match = Regex.Match(seasonKey.Trim(), @"^S0*(\d+)$", RegexOptions.IgnoreCase);
        return match.Success
            ? $"Sæson {int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)}"
            : seasonKey;
    }

    private static bool IsSamePlaylistItem(PlaylistItem left, PlaylistItem right)
    {
        if (left.ItemType != right.ItemType)
        {
            return false;
        }

        var sameUrl = string.Equals(left.Url, right.Url, StringComparison.OrdinalIgnoreCase);
        var sameSource = string.Equals(left.SourceKey, right.SourceKey, StringComparison.OrdinalIgnoreCase);
        var missingSource = string.IsNullOrWhiteSpace(left.SourceKey) || string.IsNullOrWhiteSpace(right.SourceKey);
        if (left.ItemId > 0 && right.ItemId > 0)
        {
            return left.ItemId == right.ItemId && (sameSource || sameUrl);
        }

        return sameUrl && (sameSource || missingSource);
    }

    private void ShowSelectedFavoriteOriginalName()
    {
        var selected = GetSelectedFavoriteForEditing();
        if (selected is null)
        {
            return;
        }

        var originalName = GetOriginalFavoriteName(selected);
        ShowAppMessage(
            $"Originalt navn:\n\n{originalName}",
            "Originalt navn",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private string GetOriginalFavoriteName(PlaylistItem item)
    {
        if (!string.IsNullOrWhiteSpace(item.OriginalName))
        {
            return item.OriginalName!;
        }

        return FindOriginalPlaylistItem(item)?.Name ?? item.Name;
    }

    private PlaylistItem? FindOriginalPlaylistItem(PlaylistItem item)
    {
        var source = item.ItemType switch
        {
            PlaylistItemType.Live or PlaylistItemType.Favorite => _allChannels,
            PlaylistItemType.Movie => _allMovies,
            PlaylistItemType.Series => _allSeries,
            _ => null
        };

        if (source is null)
        {
            return null;
        }

        return source.FirstOrDefault(x => IsSamePlaylistItem(x, item))
            ?? source.FirstOrDefault(x => string.Equals(x.Url, item.Url, StringComparison.OrdinalIgnoreCase));
    }

    private bool CanDownloadSelectedSeriesItem()
    {
        return _seriesList.SelectedItem is PlaylistItem selected
            && selected.ItemType == PlaylistItemType.Series
            && !string.IsNullOrWhiteSpace(selected.Url);
    }

    private bool CanFavoriteSelectedSeriesItem(PlaylistItem selected)
    {
        var searchTerm = (_frontSearchBox.Text ?? string.Empty).Trim();
        return selected.ItemType == PlaylistItemType.Series
            && (_seriesBrowserMode == BrowserMode.Root || !string.IsNullOrWhiteSpace(searchTerm));
    }

    private bool CanShowSelectedFavoriteEpg()
    {
        var selected = GetSelectedFavoriteForEditing();
        return selected is not null
            && selected.ItemType is PlaylistItemType.Live or PlaylistItemType.Favorite;
    }

    private bool CanCustomizeSelectedFavoriteEpg()
    {
        var selected = GetSelectedFavoriteForEditing();
        return selected is not null && selected.ItemType is PlaylistItemType.Live or PlaylistItemType.Favorite;
    }

    private bool CanResetSelectedFavoriteEpg()
    {
        var selected = GetSelectedFavoriteForEditing();
        return selected is not null && _favoriteEpgOverrides.ContainsKey(selected.ItemId);
    }



    private static byte[]? TryDecodeBase64(string? base64)
    {
        if (string.IsNullOrWhiteSpace(base64))
        {
            return null;
        }

        try
        {
            return Convert.FromBase64String(base64);
        }
        catch
        {
            return null;
        }
    }

    private bool CanEditSelectedFavoriteImage()
    {
        var selected = GetSelectedFavoriteForEditing();
        return selected is not null && selected.ItemType is PlaylistItemType.Live or PlaylistItemType.Favorite;
    }


    private bool CanRemoveSelectedFavoriteImage()
    {
        var selected = GetSelectedFavoriteForEditing();
        return selected is not null && _favoriteChannelImages.ContainsKey(GetFavoriteImageKey(selected));
    }

    private void RemoveSelectedFavoriteImage()
    {
        var selected = GetSelectedFavoriteForEditing();
        if (selected is null)
        {
            return;
        }

        var key = GetFavoriteImageKey(selected);
        if (!_favoriteChannelImages.Remove(key))
        {
            return;
        }

        DisposeFavoriteChannelImageCache(key);
        InvalidateListWidthCache(_favoritesSimpleList);
        UpdateListHorizontalExtent(_favoritesSimpleList);
        SaveState();
        _ = RefreshFavoritesGridAsync(loadEpgDetails: false);
    }

    private void SetSelectedFavoriteImage()
    {
        var selected = GetSelectedFavoriteForEditing();
        if (selected is null || selected.ItemType is not PlaylistItemType.Live and not PlaylistItemType.Favorite)
        {
            return;
        }

        using var dialog = new OpenFileDialog
        {
            Title = "Vælg kanalbillede",
            Filter = "Billeder|*.png;*.jpg;*.jpeg;*.bmp;*.gif|Alle filer (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            using var source = LoadBitmapCopy(dialog.FileName);
            var pngBytes = ShowFavoriteImageEditor(source);
            if (pngBytes is null)
            {
                return;
            }

            var key = GetFavoriteImageKey(selected);
            DisposeFavoriteChannelImageCache(key);
            _favoriteChannelImages[key] = new FavoriteChannelImage
            {
                ImagePngBase64 = Convert.ToBase64String(pngBytes)
            };
            InvalidateListWidthCache(_favoritesSimpleList);
            UpdateListHorizontalExtent(_favoritesSimpleList);
            SaveState();
            _ = RefreshFavoritesGridAsync(loadEpgDetails: false);
        }
        catch (Exception ex)
        {
            ShowAppMessage($"Kanalbilledet kunne ikke indlæses.\n\n{ex.Message}", "Kanalbillede", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private byte[]? ShowFavoriteImageEditor(Image source, string title = "Kanalbillede", bool drawBorder = true)
    {
        using var editor = new Form
        {
            Text = title,
            Width = 360,
            Height = 430,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MinimizeBox = false,
            MaximizeBox = false
        };

        var preview = new Panel { Dock = DockStyle.Fill, BackColor = _darkMode ? DarkInput : Color.White };
        var zoom = new TrackBar
        {
            Dock = DockStyle.Top,
            Minimum = 100,
            Maximum = 300,
            TickFrequency = 25,
            Value = 100
        };
        var zoomLabel = new Label { Dock = DockStyle.Top, Height = 26, TextAlign = ContentAlignment.MiddleCenter, Text = "Zoom: 100%" };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8) };
        var ok = new Button { Text = "Gem", DialogResult = DialogResult.OK, AutoSize = true };
        var cancel = new Button { Text = "Annuller", DialogResult = DialogResult.Cancel, AutoSize = true };
        buttons.Controls.Add(ok);
        buttons.Controls.Add(cancel);

        Image BuildPreviewImage() => CreateCircularFavoriteImage(source, zoom.Value / 100f, 128, drawBorder);
        preview.Paint += (_, e) =>
        {
            using var circular = BuildPreviewImage();
            var size = Math.Min(preview.ClientSize.Width, preview.ClientSize.Height) - 40;
            size = Math.Max(64, Math.Min(180, size));
            var x = (preview.ClientSize.Width - size) / 2;
            var y = (preview.ClientSize.Height - size) / 2;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            e.Graphics.DrawImage(circular, new Rectangle(x, y, size, size));
        };
        zoom.ValueChanged += (_, _) =>
        {
            zoomLabel.Text = $"Zoom: {zoom.Value}%";
            preview.Invalidate();
        };

        editor.Controls.Add(preview);
        editor.Controls.Add(zoomLabel);
        editor.Controls.Add(zoom);
        editor.Controls.Add(buttons);
        editor.AcceptButton = ok;
        editor.CancelButton = cancel;
        CenterButtonTextRecursive(editor);
        ApplyDialogTheme(editor);

        if (ShowInMainWindowDialog(editor) != DialogResult.OK)
        {
            return null;
        }

        using var result = BuildPreviewImage();
        using var stream = new MemoryStream();
        result.Save(stream, ImageFormat.Png);
        return stream.ToArray();
    }

    private static Bitmap LoadBitmapCopy(string path)
    {
        using var image = Image.FromFile(path);
        return new Bitmap(image);
    }

    private static Bitmap CreateCircularFavoriteImage(Image source, float zoom, int size, bool drawBorder = true)
    {
        var output = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(output);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        graphics.Clear(Color.Transparent);

        using var path = new GraphicsPath();
        path.AddEllipse(0, 0, size - 1, size - 1);
        graphics.SetClip(path);

        var scale = Math.Max(size / (float)source.Width, size / (float)source.Height) * Math.Max(1f, zoom);
        var drawWidth = source.Width * scale;
        var drawHeight = source.Height * scale;
        var dest = new RectangleF((size - drawWidth) / 2f, (size - drawHeight) / 2f, drawWidth, drawHeight);
        graphics.DrawImage(source, dest);
        graphics.ResetClip();
        if (drawBorder)
        {
            using var border = new Pen(Color.FromArgb(180, Color.White), 1f);
            graphics.DrawEllipse(border, 0, 0, size - 1, size - 1);
        }

        return output;
    }

    private string GetFavoriteImageKey(PlaylistItem item)
    {
        return $"{item.ItemType}:{item.ItemId}:{item.Url}";
    }

    private Image? GetFavoriteChannelImage(PlaylistItem item)
    {
        if (_hideChannelLogos)
        {
            return null;
        }

        var key = GetFavoriteImageKey(item);
        if (_favoriteChannelImageCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        if (_favoriteChannelImages.TryGetValue(key, out var stored) && !string.IsNullOrWhiteSpace(stored.ImagePngBase64))
        {
            try
            {
                var bytes = Convert.FromBase64String(stored.ImagePngBase64);
                using var stream = new MemoryStream(bytes);
                using var image = Image.FromStream(stream);
                _favoriteChannelImageCache[key] = new Bitmap(image);
                return _favoriteChannelImageCache[key];
            }
            catch
            {
                return null;
            }
        }

        var logoUrl = GetPlaylistChannelLogoUrl(item);
        if (string.IsNullOrWhiteSpace(logoUrl))
        {
            return null;
        }

        lock (_playlistChannelLogoLock)
        {
            if (_playlistChannelLogoCache.TryGetValue(logoUrl, out var playlistLogo))
            {
                return playlistLogo;
            }
        }

        StartLoadingPlaylistChannelLogo(logoUrl);
        return null;
    }

    private bool HasFavoriteChannelImage(PlaylistItem item)
    {
        return !_compactFavoritesView
            && !_hideChannelLogos
            && (_favoriteChannelImages.ContainsKey(GetFavoriteImageKey(item))
                || !string.IsNullOrWhiteSpace(GetPlaylistChannelLogoUrl(item)));
    }

    private string? GetPlaylistChannelLogoUrl(PlaylistItem item)
    {
        return FindOriginalPlaylistItem(item)?.LogoUrl ?? item.LogoUrl;
    }

    private void StartLoadingPlaylistChannelLogo(string logoUrl)
    {
        lock (_playlistChannelLogoLock)
        {
            if (_playlistChannelLogoCache.ContainsKey(logoUrl) || !_playlistChannelLogoLoadsInProgress.Add(logoUrl))
            {
                return;
            }
        }

        _ = LoadPlaylistChannelLogoAsync(logoUrl);
    }

    private async Task LoadPlaylistChannelLogoAsync(string logoUrl)
    {
        try
        {
            var bytes = await SharedHttpClient.GetByteArrayAsync(logoUrl);
            using var stream = new MemoryStream(bytes);
            using var image = Image.FromStream(stream);
            var bitmap = new Bitmap(image);
            lock (_playlistChannelLogoLock)
            {
                _playlistChannelLogoCache[logoUrl] = bitmap;
            }

            BeginInvokeIfReady(() =>
            {
                InvalidateListWidthCache(_favoritesSimpleList);
                UpdateListHorizontalExtent(_favoritesSimpleList);
                _ = RefreshFavoritesGridAsync(loadEpgDetails: false);
            });
        }
        catch
        {
            // Ignore broken playlist logos; channels remain visible without images.
        }
        finally
        {
            lock (_playlistChannelLogoLock)
            {
                _playlistChannelLogoLoadsInProgress.Remove(logoUrl);
            }
        }
    }

    private void DrawFavoriteChannelImage(Graphics graphics, PlaylistItem item, Rectangle bounds)
    {
        var image = GetFavoriteChannelImage(item);
        if (image is null)
        {
            return;
        }

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        graphics.DrawImage(image, bounds);
    }

    private void DisposeFavoriteChannelImageCache(string key)
    {
        if (_favoriteChannelImageCache.Remove(key, out var image))
        {
            image.Dispose();
        }
    }

    private void ClearFavoriteChannelImageCache()
    {
        foreach (var image in _favoriteChannelImageCache.Values)
        {
            image.Dispose();
        }

        _favoriteChannelImageCache.Clear();
        lock (_playlistChannelLogoLock)
        {
            foreach (var image in _playlistChannelLogoCache.Values)
            {
                image.Dispose();
            }

            _playlistChannelLogoCache.Clear();
            _playlistChannelLogoLoadsInProgress.Clear();
        }
    }

    private bool CanShowSelectedChannelEpg()
    {
        return _channelsList.SelectedItem is PlaylistItem selected
            && selected.ItemType is PlaylistItemType.Live or PlaylistItemType.Favorite;
    }

    private async Task ShowSelectedChannelEpgAsync()
    {
        if (!CanShowSelectedChannelEpg() || _channelsList.SelectedItem is not PlaylistItem selected)
        {
            return;
        }

        await ShowEpgDialogForChannelAsync(selected);
    }

    private async Task ShowSelectedFavoriteEpgAsync()
    {
        var selected = GetSelectedFavoriteForEditing();
        if (selected is null || selected.ItemType is not PlaylistItemType.Live and not PlaylistItemType.Favorite)
        {
            return;
        }

        await ShowEpgDialogForChannelAsync(selected);
    }


    private void ConfigureDarkComboBox(ComboBox comboBox)
    {
        comboBox.BackColor = DarkInput;
        comboBox.ForeColor = DarkText;
        comboBox.FlatStyle = FlatStyle.Flat;
        comboBox.DrawMode = DrawMode.OwnerDrawFixed;
        if (_darkComboBoxes.Add(comboBox))
        {
            comboBox.DrawItem += (_, e) =>
            {
                if (e.Index < 0)
                {
                    return;
                }

                var selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
                using var backgroundBrush = new SolidBrush(selected ? DarkAccent : DarkInput);
                e.Graphics.FillRectangle(backgroundBrush, e.Bounds);
                var textBounds = new Rectangle(e.Bounds.Left + 4, e.Bounds.Top, Math.Max(0, e.Bounds.Width - 8), e.Bounds.Height);
                TextRenderer.DrawText(e.Graphics, comboBox.Items[e.Index]?.ToString() ?? string.Empty, e.Font ?? comboBox.Font, textBounds, DarkText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            };
        }
    }

    private void ApplyDarkDateTimePickerTheme(DateTimePicker dateTimePicker)
    {
        dateTimePicker.BackColor = DarkInput;
        dateTimePicker.ForeColor = DarkText;
        dateTimePicker.CalendarMonthBackground = DarkInput;
        dateTimePicker.CalendarForeColor = DarkText;
        dateTimePicker.CalendarTitleBackColor = DarkPanel;
        dateTimePicker.CalendarTitleForeColor = DarkText;
        dateTimePicker.CalendarTrailingForeColor = MutedText;
        ApplyNativeScrollBarTheme(dateTimePicker, darkMode: true);
        if (_darkDateTimePickers.Add(dateTimePicker))
        {
            dateTimePicker.DropDown += (_, _) => BeginInvokeIfReady(() => ApplyDarkDateTimePickerCalendarTheme(dateTimePicker));
        }
    }

    private void ApplyDarkDateTimePickerCalendarTheme(DateTimePicker dateTimePicker)
    {
        if (!dateTimePicker.IsHandleCreated)
        {
            return;
        }

        var monthCalendarHandle = SendMessage(dateTimePicker.Handle, DtmGetMonthCal, IntPtr.Zero, IntPtr.Zero);
        ApplyDarkNativeWindowTheme(monthCalendarHandle);
    }

    private void ConfigureDarkListView(ListView listView)
    {
        listView.BackColor = DarkInput;
        listView.ForeColor = DarkText;
        listView.OwnerDraw = true;
        if (!_darkListViews.Add(listView))
        {
            return;
        }

        listView.DrawColumnHeader += (_, e) =>
        {
            using var backgroundBrush = new SolidBrush(DarkPanel);
            e.Graphics.FillRectangle(backgroundBrush, e.Bounds);
            TextRenderer.DrawText(e.Graphics, e.Header?.Text ?? string.Empty, listView.Font, e.Bounds, DarkText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        };
        listView.DrawItem += (_, e) => e.DrawDefault = false;
        listView.DrawSubItem += (_, e) =>
        {
            var selected = e.Item?.Selected == true;
            using var backgroundBrush = new SolidBrush(selected ? DarkAccent : DarkInput);
            e.Graphics.FillRectangle(backgroundBrush, e.Bounds);
            var textBounds = new Rectangle(e.Bounds.Left + 4, e.Bounds.Top, Math.Max(0, e.Bounds.Width - 8), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, e.SubItem?.Text ?? string.Empty, listView.Font, textBounds, DarkText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        };
    }

    private void ConfigureTvGuidePlayButton(Button button)
    {
        ConfigurePlaybackControlButton(button);
        ApplyPlaybackButtonImage(button, PlayButtonImageFileName, L("Afspil", "Play"));
        button.UseVisualStyleBackColor = false;
        button.FlatStyle = FlatStyle.Flat;
        ApplyStandardPlaybackButtonColors(button);
        button.Cursor = Cursors.Hand;
    }

    private async Task ShowTvGuideAsync()
    {
        var favoriteChannels = _favorites
            .Where(x => x.ItemType is PlaylistItemType.Live or PlaylistItemType.Favorite)
            .ToList();
        if (favoriteChannels.Count == 0)
        {
            ShowAppMessage("Ingen favoritkanaler fundet.", "TV-Guide", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        await EnsureEpgLoadedAsync();

        using var dialog = new Form
        {
            Text = "TV-Guide",
            Width = 980,
            Height = 620,
            StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false,
            MaximizeBox = true
        };

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1,
            Padding = new Padding(10),
            Margin = Padding.Empty
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, PlaybackIconButtonSize.Height + 8));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var channelSelector = new ComboBox
        {
            Dock = DockStyle.Left,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 340,
            IntegralHeight = false,
            MaxDropDownItems = 16
        };
        channelSelector.Items.Add(TvGuideSelectorItem.AllChannels);
        foreach (var channel in favoriteChannels)
        {
            channelSelector.Items.Add(new TvGuideSelectorItem(channel));
        }

        channelSelector.SelectedIndex = 0;
        ConfigureDarkComboBox(channelSelector);

        var contentHost = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };

        PlaylistItem? selectedPlaybackChannel = null;
        Control? selectedPlaybackChannelControl = null;
        Button? selectedPlaybackChannelInlineButton = null;
        var headerPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        var playSelectedChannelButton = new Button
        {
            Text = "Afspil",
            Width = 96,
            Height = 30,
            Margin = new Padding(8, 0, 0, 0),
            Visible = false,
            Enabled = false,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false,
            BackColor = Color.FromArgb(0, 96, 190),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        ConfigureTvGuidePlayButton(playSelectedChannelButton);
        playSelectedChannelButton.Margin = new Padding(8, 4, 0, 4);
        var closeTvGuideButton = new Button
        {
            Text = "Luk",
            Width = 80,
            Height = 30,
            Margin = new Padding(8, 0, 0, 0),
            Cursor = Cursors.Hand
        };
        closeTvGuideButton.Click += (_, _) => dialog.Close();
        headerPanel.Controls.Add(channelSelector);
        headerPanel.Controls.Add(closeTvGuideButton);
        headerPanel.Controls.Add(playSelectedChannelButton);

        void SelectPlaybackChannel(PlaylistItem channel, Control? markerControl = null, Button? inlinePlayButton = null)
        {
            if (selectedPlaybackChannelControl is not null && !selectedPlaybackChannelControl.IsDisposed)
            {
                selectedPlaybackChannelControl.BackColor = DarkInput;
            }

            if (selectedPlaybackChannelInlineButton is not null && !selectedPlaybackChannelInlineButton.IsDisposed)
            {
                selectedPlaybackChannelInlineButton.Visible = false;
            }

            selectedPlaybackChannel = channel;
            selectedPlaybackChannelControl = markerControl;
            selectedPlaybackChannelInlineButton = inlinePlayButton;
            if (selectedPlaybackChannelControl is not null && !selectedPlaybackChannelControl.IsDisposed)
            {
                selectedPlaybackChannelControl.BackColor = Color.FromArgb(54, 70, 95);
            }

            if (selectedPlaybackChannelInlineButton is not null && !selectedPlaybackChannelInlineButton.IsDisposed)
            {
                selectedPlaybackChannelInlineButton.Visible = true;
                selectedPlaybackChannelInlineButton.BringToFront();
            }

            playSelectedChannelButton.Visible = inlinePlayButton is null;
            playSelectedChannelButton.Enabled = inlinePlayButton is null;
            playSelectedChannelButton.Cursor = Cursors.Hand;
        }

        playSelectedChannelButton.Click += async (_, _) =>
        {
            if (selectedPlaybackChannel is null)
            {
                return;
            }

            await PlayItemAsync(selectedPlaybackChannel);
        };

        TvGuideEpgListItem? selectedRecordingItem = null;
        var recordingMenu = CreateContextMenuStrip();
        var recordMenuItem = recordingMenu.Items.Add("Optag", null, (_, _) =>
        {
            if (selectedRecordingItem is null)
            {
                return;
            }

            var recordingKey = CreateRecordingKey(selectedRecordingItem.Channel, selectedRecordingItem.Entry, selectedRecordingItem.StartUtc, selectedRecordingItem.EndUtc);
            if (_scheduledRecordings.TryGetValue(recordingKey, out var existingRecording))
            {
                if (existingRecording.HasStarted)
                {
                    StopScheduledRecording(recordingKey, selectedRecordingItem.Entry.Title);
                }
                else
                {
                    CancelScheduledRecording(recordingKey, selectedRecordingItem.Entry.Title);
                }
                PopulateGuide();
                return;
            }

            ScheduleEpgRecording(selectedRecordingItem.Channel, selectedRecordingItem.Entry, selectedRecordingItem.StartUtc, selectedRecordingItem.EndUtc, recordingKey);
            PopulateGuide();
        });
        recordingMenu.Opening += (_, e) =>
        {
            if (selectedRecordingItem is null)
            {
                e.Cancel = true;
                return;
            }

            var recordingKey = CreateRecordingKey(selectedRecordingItem.Channel, selectedRecordingItem.Entry, selectedRecordingItem.StartUtc, selectedRecordingItem.EndUtc);
            if (_scheduledRecordings.TryGetValue(recordingKey, out var existingRecording))
            {
                recordMenuItem.Text = existingRecording.HasStarted ? "Stop optagelse" : "Annuller optagelse";
                return;
            }

            var isInProgress = selectedRecordingItem.StartUtc <= DateTime.UtcNow && selectedRecordingItem.EndUtc > DateTime.UtcNow;
            recordMenuItem.Text = isInProgress ? "Optag fra nu" : "Optag";
        };

        void ShowChannelList(PlaylistItem channel)
        {
            SelectPlaybackChannel(channel);
            var list = new ListBox
            {
                Dock = DockStyle.Fill,
                Font = new Font(Font.FontFamily, Font.Size + 1f, FontStyle.Regular),
                HorizontalScrollbar = true,
                BackColor = DarkInput,
                ForeColor = DarkText,
                ContextMenuStrip = recordingMenu
            };
            ConfigureTvGuideRecordingListBox(list, item => item is TvGuideEpgListItem tvGuideItem
                && IsEpgEntryRecordingOrScheduled(tvGuideItem.Channel, tvGuideItem.Entry, tvGuideItem.StartUtc, tvGuideItem.EndUtc));
            list.MouseDown += (_, e) =>
            {
                if (e.Button != MouseButtons.Right)
                {
                    return;
                }

                var index = list.IndexFromPoint(e.Location);
                if (index >= 0)
                {
                    list.SelectedIndex = index;
                    selectedRecordingItem = list.Items[index] as TvGuideEpgListItem;
                }
                else
                {
                    selectedRecordingItem = null;
                }
            };
            list.SelectedIndexChanged += (_, _) => selectedRecordingItem = list.SelectedItem as TvGuideEpgListItem;

            var entries = GetUpcomingEpgEntries(channel, 48);
            if (entries.Count == 0)
            {
                list.Items.Add("Ingen TV-Guide de næste 48 timer for denne kanal");
            }
            else
            {
                foreach (var entry in entries)
                {
                    list.Items.Add(CreateTvGuideListItem(channel, entry, showChannelName: false));
                }
            }

            contentHost.Controls.Add(list);
        }

        void ShowAllChannelsSchedule()
        {
            const int rowHeight = 66;
            const int minutes = 48 * 60;
            const int pixelsPerMinute = 4;
            const int channelColumnWidth = 220;
            var axisWidth = minutes * pixelsPerMinute;
            var totalHeight = Math.Max(rowHeight, favoriteChannels.Count * rowHeight);
            var nowEpgTime = GetCurrentEpgTime();
            var windowStart = new DateTime(
                nowEpgTime.Year,
                nowEpgTime.Month,
                nowEpgTime.Day,
                nowEpgTime.Hour,
                nowEpgTime.Minute < 30 ? 0 : 30,
                0,
                DateTimeKind.Unspecified);
            var windowEnd = windowStart.AddMinutes(minutes);

            var scheduleHost = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = DarkPanel
            };
            scheduleHost.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, channelColumnWidth));
            scheduleHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            scheduleHost.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var frozenChannelPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = DarkPanel
            };
            var channelStack = new Panel
            {
                Width = channelColumnWidth,
                Height = totalHeight,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = DarkPanel
            };
            frozenChannelPanel.Controls.Add(channelStack);

            var timelineScroll = new HorizontalTouchScrollPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = DarkPanel
            };
            var timelineCanvas = new Panel
            {
                Width = axisWidth,
                Height = totalHeight,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = DarkSurface
            };
            timelineScroll.Controls.Add(timelineCanvas);

            void SyncFrozenChannels()
            {
                channelStack.Location = new Point(0, -timelineScroll.VerticalScroll.Value);
            }

            void RelayFrozenChannelMouseWheel(object? sender, MouseEventArgs e)
            {
                if (!timelineScroll.VerticalScroll.Visible)
                {
                    return;
                }

                var target = timelineScroll.VerticalScroll.Value - e.Delta;
                target = Math.Max(timelineScroll.VerticalScroll.Minimum, Math.Min(timelineScroll.VerticalScroll.Maximum - timelineScroll.VerticalScroll.LargeChange + 1, target));
                timelineScroll.VerticalScroll.Value = target;
                timelineScroll.PerformLayout();
                SyncFrozenChannels();
            }

            void AttachFrozenChannelMouseWheelRelay(Control control)
            {
                control.MouseWheel += RelayFrozenChannelMouseWheel;
                foreach (Control child in control.Controls)
                {
                    AttachFrozenChannelMouseWheelRelay(child);
                }
            }

            timelineScroll.Scroll += (_, _) => SyncFrozenChannels();
            timelineScroll.MouseWheel += (_, _) => SyncFrozenChannels();
            timelineScroll.Resize += (_, _) => SyncFrozenChannels();
            frozenChannelPanel.MouseWheel += RelayFrozenChannelMouseWheel;
            channelStack.MouseWheel += RelayFrozenChannelMouseWheel;

            for (var row = 0; row < favoriteChannels.Count; row++)
            {
                var channel = favoriteChannels[row];
                var rowTop = row * rowHeight;
                var channelLabel = CreateTvGuideChannelLabel(channel, channelColumnWidth, rowHeight);
                channelLabel.Location = new Point(0, rowTop);
                channelLabel.Cursor = Cursors.Default;
                var inlinePlayButton = new Button
                {
                    Text = "Afspil",
                    Width = 74,
                    Height = 30,
                    Location = new Point(Math.Max(4, channelColumnWidth - 82), Math.Max(4, (rowHeight - 30) / 2)),
                    Anchor = AnchorStyles.Top | AnchorStyles.Right,
                    Visible = false,
                    Cursor = Cursors.Hand,
                    UseVisualStyleBackColor = false,
                    BackColor = Color.FromArgb(0, 96, 190),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat
                };
                ConfigureTvGuidePlayButton(inlinePlayButton);
                inlinePlayButton.Location = new Point(
                    Math.Max(4, channelColumnWidth - inlinePlayButton.Width - 8),
                    Math.Max(0, (rowHeight - inlinePlayButton.Height) / 2));
                inlinePlayButton.Click += async (_, _) =>
                {
                    SelectPlaybackChannel(channel, channelLabel, inlinePlayButton);
                    await PlayItemAsync(channel);
                };
                channelLabel.Controls.Add(inlinePlayButton);
                inlinePlayButton.BringToFront();
                channelLabel.Click += (_, _) => SelectPlaybackChannel(channel, channelLabel, inlinePlayButton);
                foreach (Control child in channelLabel.Controls)
                {
                    if (ReferenceEquals(child, inlinePlayButton))
                    {
                        continue;
                    }

                    child.Cursor = Cursors.Default;
                    child.Click += (_, _) => SelectPlaybackChannel(channel, channelLabel, inlinePlayButton);
                }
                AttachFrozenChannelMouseWheelRelay(channelLabel);
                channelStack.Controls.Add(channelLabel);

                var rowHost = new FlowLayoutPanel
                {
                    FlowDirection = FlowDirection.LeftToRight,
                    WrapContents = false,
                    AutoSize = false,
                    Width = axisWidth,
                    Height = rowHeight,
                    Location = new Point(0, rowTop),
                    Margin = Padding.Empty,
                    Padding = Padding.Empty,
                    BackColor = DarkSurface
                };

                var entries = GetUpcomingEpgEntries(channel, 48)
                    .Where(entry => GetEpgDisplayTime(entry.EndUtc) > windowStart && GetEpgDisplayTime(entry.StartUtc) < windowEnd)
                    .OrderBy(entry => entry.StartUtc)
                    .ToList();
                var currentX = 0;
                foreach (var entry in entries)
                {
                    var adjustedStart = GetEpgDisplayTime(entry.StartUtc);
                    var adjustedEnd = GetEpgDisplayTime(entry.EndUtc);
                    var clippedStart = adjustedStart < windowStart ? windowStart : adjustedStart;
                    var clippedEnd = adjustedEnd > windowEnd ? windowEnd : adjustedEnd;
                    var startMinutes = Math.Max(0, (int)Math.Round((clippedStart - windowStart).TotalMinutes));
                    var endMinutes = Math.Min(minutes, (int)Math.Round((clippedEnd - windowStart).TotalMinutes));
                    var gap = Math.Max(0, (startMinutes * pixelsPerMinute) - currentX);
                    if (gap > 0)
                    {
                        rowHost.Controls.Add(new Panel { Width = gap, Height = rowHeight, Margin = Padding.Empty });
                        currentX += gap;
                    }

                    var width = Math.Max(120, Math.Max(1, endMinutes - startMinutes) * pixelsPerMinute);
                    var item = CreateTvGuideListItem(channel, entry, showChannelName: false);
                    var program = new Panel
                    {
                        Width = width,
                        Height = rowHeight,
                        Margin = Padding.Empty,
                        Padding = new Padding(4, 3, 4, 3),
                        BorderStyle = BorderStyle.FixedSingle,
                        BackColor = entry.StartUtc <= DateTime.UtcNow && entry.EndUtc > DateTime.UtcNow
                            ? Color.FromArgb(19, 76, 34)
                            : DarkInput,
                        Tag = item,
                        ContextMenuStrip = recordingMenu
                    };
                    var timeLabel = new Label
                    {
                        Dock = DockStyle.Top,
                        Height = 20,
                        Margin = Padding.Empty,
                        Padding = Padding.Empty,
                        ForeColor = DarkText,
                        BackColor = Color.Transparent,
                        TextAlign = ContentAlignment.MiddleLeft,
                        AutoEllipsis = true,
                        Text = $"{FormatEpgDate(adjustedStart)} {adjustedStart:HH:mm}-{adjustedEnd:HH:mm}",
                        ContextMenuStrip = recordingMenu
                    };
                    var titleLabel = new Label
                    {
                        Dock = DockStyle.Fill,
                        Margin = Padding.Empty,
                        Padding = Padding.Empty,
                        ForeColor = DarkText,
                        BackColor = Color.Transparent,
                        TextAlign = ContentAlignment.TopLeft,
                        AutoEllipsis = true,
                        Font = new Font(Font, FontStyle.Bold),
                        Text = entry.Title,
                        ContextMenuStrip = recordingMenu
                    };
                    void SelectProgramForRecording() => selectedRecordingItem = program.Tag as TvGuideEpgListItem;
                    program.MouseDown += (_, e) =>
                    {
                        if (e.Button == MouseButtons.Right)
                        {
                            SelectProgramForRecording();
                        }
                    };
                    timeLabel.MouseDown += (_, e) =>
                    {
                        if (e.Button == MouseButtons.Right)
                        {
                            SelectProgramForRecording();
                        }
                    };
                    titleLabel.MouseDown += (_, e) =>
                    {
                        if (e.Button == MouseButtons.Right)
                        {
                            SelectProgramForRecording();
                        }
                    };
                    program.Controls.Add(titleLabel);
                    program.Controls.Add(timeLabel);
                    if (IsEpgEntryRecordingOrScheduled(channel, entry, entry.StartUtc, entry.EndUtc))
                    {
                        var recordingDot = CreateRecordingDot(10);
                        recordingDot.Location = new Point(Math.Max(0, width - 16), 5);
                        recordingDot.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                        program.Controls.Add(recordingDot);
                        recordingDot.BringToFront();
                    }
                    rowHost.Controls.Add(program);
                    currentX += width;
                }

                if (entries.Count == 0)
                {
                    rowHost.Controls.Add(new Label
                    {
                        Text = "Ingen TV-Guide de næste 48 timer",
                        Width = axisWidth,
                        Height = rowHeight,
                        TextAlign = ContentAlignment.MiddleLeft,
                        Padding = new Padding(8, 0, 0, 0),
                        ForeColor = DarkText
                    });
                }

                timelineCanvas.Controls.Add(rowHost);
            }

            scheduleHost.Controls.Add(frozenChannelPanel, 0, 0);
            scheduleHost.Controls.Add(timelineScroll, 1, 0);
            contentHost.Controls.Add(scheduleHost);
        }

        void PopulateGuide()
        {
            selectedRecordingItem = null;
            selectedPlaybackChannelControl = null;
            if (selectedPlaybackChannelInlineButton is not null && !selectedPlaybackChannelInlineButton.IsDisposed)
            {
                selectedPlaybackChannelInlineButton.Visible = false;
            }
            selectedPlaybackChannelInlineButton = null;
            playSelectedChannelButton.Visible = false;
            playSelectedChannelButton.Enabled = false;
            contentHost.Controls.Clear();
            if (channelSelector.SelectedItem is TvGuideSelectorItem { ShowAllChannels: false, Channel: { } selectedChannel })
            {
                ShowChannelList(selectedChannel);
            }
            else
            {
                ShowAllChannelsSchedule();
            }

            ApplyDynamicDialogContentTheme(contentHost);
        }

        root.Controls.Add(headerPanel, 0, 0);
        root.Controls.Add(contentHost, 0, 1);
        dialog.Controls.Add(root);
        CenterButtonTextRecursive(dialog);
        ApplyDialogTheme(dialog);

        channelSelector.SelectedIndexChanged += (_, _) => PopulateGuide();
        PopulateGuide();
        ShowInMainWindowDialog(dialog);
    }

    private PlaylistItem? GetCurrentTvGuideChannel()
    {
        if (_currentPlayingItem?.ItemType is PlaylistItemType.Live or PlaylistItemType.Favorite)
        {
            return _currentPlayingItem;
        }

        var selected = GetSelectedFavoriteForEditing();
        return selected?.ItemType is PlaylistItemType.Live or PlaylistItemType.Favorite ? selected : null;
    }

    private List<EpgEntry> GetUpcomingEpgEntries(PlaylistItem channel, int hours)
    {
        var channelId = ResolveEpgChannelId(channel);
        if (string.IsNullOrWhiteSpace(channelId) || !_epgEntriesByChannel.TryGetValue(channelId, out var entries))
        {
            return [];
        }

        var now = GetCurrentEpgTime();
        var end = now.AddHours(hours);
        return entries
            .Where(x => GetEpgDisplayTime(x.EndUtc) > now && GetEpgDisplayTime(x.StartUtc) < end)
            .OrderBy(x => GetEpgDisplayTime(x.StartUtc))
            .ThenBy(x => GetEpgDisplayTime(x.EndUtc))
            .ToList();
    }

    private TvGuideEpgListItem CreateTvGuideListItem(PlaylistItem channel, EpgEntry entry, bool showChannelName)
    {
        return new TvGuideEpgListItem(
            channel,
            entry,
            GetEpgDisplayTime(entry.StartUtc),
            GetEpgDisplayTime(entry.EndUtc),
            entry.StartUtc,
            entry.EndUtc,
            showChannelName);
    }

    private bool IsEpgEntryRecordingOrScheduled(PlaylistItem channel, EpgEntry entry, DateTime startUtc, DateTime endUtc)
    {
        var recordingKey = CreateRecordingKey(channel, entry, startUtc, endUtc);
        if (_scheduledRecordings.ContainsKey(recordingKey))
        {
            return true;
        }

        var now = DateTime.UtcNow;
        return startUtc <= now
            && endUtc > now
            && _activeLiveRecordings.Any(recording => string.Equals(recording.SourceUrl, channel.Url, StringComparison.OrdinalIgnoreCase));
    }

    private static Panel CreateRecordingDot(int size)
    {
        return new RoundRecordingDot
        {
            Width = size,
            Height = size,
            Margin = Padding.Empty
        };
    }

    private void ConfigureTvGuideRecordingListBox(ListBox list, Func<object, bool> isRecording)
    {
        list.DrawMode = DrawMode.OwnerDrawFixed;
        list.ItemHeight = Math.Max(list.ItemHeight, (int)Math.Ceiling(list.Font.GetHeight()) + 8);
        list.BackColor = DarkSurface;
        list.ForeColor = DarkText;
        list.DrawItem += (_, e) =>
        {
            if (e.Index < 0 || e.Index >= list.Items.Count)
            {
                return;
            }

            e.DrawBackground();
            var item = list.Items[e.Index];
            var bounds = e.Bounds;
            var foreColor = (e.State & DrawItemState.Selected) == DrawItemState.Selected
                ? SystemColors.HighlightText
                : list.ForeColor;
            var textBounds = new Rectangle(bounds.Left + 4, bounds.Top, Math.Max(1, bounds.Width - 8), bounds.Height);
            if (isRecording(item))
            {
                var dotSize = 10;
                var dotBounds = new Rectangle(bounds.Left + 6, bounds.Top + Math.Max(0, (bounds.Height - dotSize) / 2), dotSize, dotSize);
                using var dotBrush = new SolidBrush(Color.Red);
                e.Graphics.FillEllipse(dotBrush, dotBounds);
                textBounds = new Rectangle(bounds.Left + 22, bounds.Top, Math.Max(1, bounds.Width - 26), bounds.Height);
            }

            TextRenderer.DrawText(
                e.Graphics,
                item?.ToString() ?? string.Empty,
                list.Font,
                textBounds,
                foreColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            e.DrawFocusRectangle();
        };
    }

    private Panel CreateTvGuideChannelLabel(PlaylistItem channel, int width, int height)
    {
        var host = new Panel
        {
            Width = width,
            Height = height,
            Margin = Padding.Empty,
            Padding = new Padding(4),
            BackColor = DarkInput,
            BorderStyle = BorderStyle.FixedSingle,
            Cursor = Cursors.Hand
        };

        var nameLabel = new Label
        {
            Dock = DockStyle.Fill,
            Text = channel.Name,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            ForeColor = DarkText,
            BackColor = Color.Transparent,
            Cursor = Cursors.Hand,
            Padding = new Padding(6, 0, 4, 0)
        };

        host.Controls.Add(nameLabel);

        if (HasFavoriteChannelImage(channel))
        {
            var imagePanel = new Panel
            {
                Dock = DockStyle.Left,
                Width = FavoriteChannelImageSize + (FavoriteChannelImageMargin * 2),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            imagePanel.Paint += (_, e) =>
            {
                var imageBounds = new Rectangle(
                    FavoriteChannelImageMargin,
                    Math.Max(0, (imagePanel.Height - FavoriteChannelImageSize) / 2),
                    FavoriteChannelImageSize,
                    FavoriteChannelImageSize);
                DrawFavoriteChannelImage(e.Graphics, channel, imageBounds);
            };
            host.Controls.Add(imagePanel);
        }
        host.MouseDoubleClick += async (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                await PlayFavoriteAsync(channel);
            }
        };
        nameLabel.MouseDoubleClick += async (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                await PlayFavoriteAsync(channel);
            }
        };
        return host;
    }

    private async Task ShowEpgDialogForChannelAsync(PlaylistItem selected)
    {
        await EnsureEpgLoadedAsync();
        var channelId = ResolveEpgChannelId(selected);
        if (string.IsNullOrWhiteSpace(channelId) || !_epgEntriesByChannel.TryGetValue(channelId, out var entries))
        {
            ShowAppMessage("Ingen TV-Guide fundet for denne kanal.");
            return;
        }

        var now = GetCurrentEpgTime();
        var nextFortyEightHours = now.AddHours(48);
        var upcoming = entries
            .Where(x => GetEpgDisplayTime(x.EndUtc) > now && GetEpgDisplayTime(x.StartUtc) < nextFortyEightHours)
            .OrderBy(x => GetEpgDisplayTime(x.StartUtc))
            .ThenBy(x => GetEpgDisplayTime(x.EndUtc))
            .ToList();
        if (upcoming.Count == 0)
        {
            ShowAppMessage("Ingen TV-Guide de næste 48 timer for denne kanal.");
            return;
        }

        using var dialog = new Form
        {
            Text = $"TV-Guide - {selected.Name} (næste 48 timer)",
            Width = 760,
            Height = 420,
            StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false,
            MaximizeBox = false
        };

        var list = new ListBox
        {
            Dock = DockStyle.Fill,
            Font = new Font(Font.FontFamily, Font.Size + 1f, FontStyle.Regular)
        };
        ConfigureTvGuideRecordingListBox(list, item => item is EpgDialogListItem epgItem
            && IsEpgEntryRecordingOrScheduled(selected, epgItem.Entry, epgItem.StartUtc, epgItem.EndUtc));
        var recordingMenu = CreateContextMenuStrip();
        var recordMenuItem = recordingMenu.Items.Add("Optag", null, (_, _) =>
        {
            if (list.SelectedItem is not EpgDialogListItem selectedEntry)
            {
                return;
            }

            var recordingKey = CreateRecordingKey(selected, selectedEntry.Entry, selectedEntry.StartUtc, selectedEntry.EndUtc);
            if (_scheduledRecordings.TryGetValue(recordingKey, out var existingRecording))
            {
                if (existingRecording.HasStarted)
                {
                    StopScheduledRecording(recordingKey, selectedEntry.Entry.Title);
                }
                else
                {
                    CancelScheduledRecording(recordingKey, selectedEntry.Entry.Title);
                }
                list.Invalidate();
                return;
            }

            ScheduleEpgRecording(selected, selectedEntry.Entry, selectedEntry.StartUtc, selectedEntry.EndUtc, recordingKey);
            list.Invalidate();
        });
        recordingMenu.Opening += (_, e) =>
        {
            if (list.SelectedItem is not EpgDialogListItem selectedEntry)
            {
                e.Cancel = true;
                return;
            }

            var recordingKey = CreateRecordingKey(selected, selectedEntry.Entry, selectedEntry.StartUtc, selectedEntry.EndUtc);
            if (_scheduledRecordings.TryGetValue(recordingKey, out var existingRecording))
            {
                recordMenuItem.Text = existingRecording.HasStarted ? "Stop optagelse" : "Annuller optagelse";
                return;
            }

            var isInProgress = selectedEntry.StartUtc <= DateTime.UtcNow && selectedEntry.EndUtc > DateTime.UtcNow;
            recordMenuItem.Text = isInProgress ? "Optag fra nu" : "Optag";
        };
        list.ContextMenuStrip = recordingMenu;
        list.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Right)
            {
                return;
            }

            var index = list.IndexFromPoint(e.Location);
            if (index < 0)
            {
                return;
            }

            list.SelectedIndex = index;
        };

        foreach (var entry in upcoming)
        {
            var adjustedStart = GetEpgDisplayTime(entry.StartUtc);
            var adjustedEnd = GetEpgDisplayTime(entry.EndUtc);
            list.Items.Add(new EpgDialogListItem(entry, adjustedStart, adjustedEnd, entry.StartUtc, entry.EndUtc));
        }

        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = PlaybackIconButtonSize.Height + 16,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8),
            WrapContents = false
        };
        var closeButton = new Button { Text = "Luk", Width = 90, Height = 28, Margin = new Padding(3, 6, 3, 3) };
        var playButton = new Button { Text = "Afspil", Width = PlaybackIconButtonSize.Width, Height = PlaybackIconButtonSize.Height, Margin = new Padding(3, 0, 3, 0) };
        ConfigureTvGuidePlayButton(playButton);
        playButton.Margin = new Padding(3, 0, 3, 0);
        closeButton.Click += (_, _) => dialog.Close();
        playButton.Click += async (_, _) =>
        {
            await PlayItemAsync(selected);
            dialog.Close();
        };
        buttonPanel.Controls.Add(closeButton);
        buttonPanel.Controls.Add(playButton);

        dialog.Controls.Add(list);
        dialog.Controls.Add(buttonPanel);
        CenterButtonTextRecursive(dialog);
        ApplyDialogTheme(dialog);
        ShowInMainWindowDialog(dialog);
    }

    private void InsertSelectedFavoriteEpg()
    {
        var selectedFavorite = GetSelectedFavoriteForEditing();
        if (selectedFavorite is null)
        {
            return;
        }

        var source = _allChannels
            .Where(x => string.Equals(x.SourceKey, selectedFavorite.SourceKey, StringComparison.OrdinalIgnoreCase))
            .Where(x => !string.IsNullOrWhiteSpace(x.EpgChannelId))
            .Where(x => ResolveKnownEpgChannelId(x.EpgChannelId!, selectedFavorite.SourceKey) is not null)
            .OrderBy(x => x.Name)
            .ToList();
        if (source.Count == 0)
        {
            ShowAppMessage("Ingen kanaler med TV-Guide fundet.");
            return;
        }

        var picked = PickChannelDialog("Vælg kanal med TV-Guide der skal indsættes", source);
        if (picked is null || string.IsNullOrWhiteSpace(picked.EpgChannelId))
        {
            return;
        }

        _favoriteEpgOverrides[selectedFavorite.ItemId] = picked.EpgChannelId;
        _epgCache.Clear();
        _favoriteCurrentProgramTitleCache.Clear();
        _ = RefreshFavoritesGridAsync();
        SaveState();
    }

    private void ResetSelectedFavoriteEpg()
    {
        var selectedFavorite = GetSelectedFavoriteForEditing();
        if (selectedFavorite is null)
        {
            return;
        }

        if (_favoriteEpgOverrides.Remove(selectedFavorite.ItemId))
        {
            _epgCache.Clear();
            _favoriteCurrentProgramTitleCache.Clear();
            _ = RefreshFavoritesGridAsync();
            SaveState();
        }
    }

    private string? ResolveEpgChannelId(PlaylistItem item)
    {
        var original = _allChannels.FirstOrDefault(x =>
                x.ItemId == item.ItemId
                && string.Equals(x.SourceKey, item.SourceKey, StringComparison.OrdinalIgnoreCase))
            ?? _allChannels.FirstOrDefault(x => string.Equals(x.Url, item.Url, StringComparison.OrdinalIgnoreCase));
        var sourceKey = string.IsNullOrWhiteSpace(item.SourceKey) ? original?.SourceKey : item.SourceKey;

        if (_favoriteEpgOverrides.TryGetValue(item.ItemId, out var overrideId) && !string.IsNullOrWhiteSpace(overrideId))
        {
            return ResolveKnownEpgChannelId(overrideId, sourceKey);
        }

        foreach (var candidate in GetEpgChannelCandidates(item, original))
        {
            var resolved = ResolveKnownEpgChannelId(candidate, sourceKey);
            if (!string.IsNullOrWhiteSpace(resolved))
            {
                return resolved;
            }
        }

        var fallback = original?.EpgChannelId ?? item.EpgChannelId;
        return string.IsNullOrWhiteSpace(fallback) ? null : ResolveKnownEpgChannelId(fallback, sourceKey);
    }

    private IEnumerable<string> GetEpgChannelCandidates(PlaylistItem item, PlaylistItem? original)
    {
        if (!string.IsNullOrWhiteSpace(original?.EpgChannelId))
        {
            yield return original.EpgChannelId!;
        }
        if (!string.IsNullOrWhiteSpace(item.EpgChannelId))
        {
            yield return item.EpgChannelId!;
        }
        if (!string.IsNullOrWhiteSpace(original?.Name))
        {
            yield return original.Name;
            foreach (var candidate in GetDerivedEpgChannelCandidates(original.Name))
            {
                yield return candidate;
            }
        }
        if (!string.IsNullOrWhiteSpace(original?.OriginalName))
        {
            yield return original.OriginalName!;
            foreach (var candidate in GetDerivedEpgChannelCandidates(original.OriginalName))
            {
                yield return candidate;
            }
        }
        if (!string.IsNullOrWhiteSpace(item.Name))
        {
            yield return item.Name;
            foreach (var candidate in GetDerivedEpgChannelCandidates(item.Name))
            {
                yield return candidate;
            }
        }
        if (!string.IsNullOrWhiteSpace(item.OriginalName))
        {
            yield return item.OriginalName!;
            foreach (var candidate in GetDerivedEpgChannelCandidates(item.OriginalName))
            {
                yield return candidate;
            }
        }
    }

    private static IEnumerable<string> GetDerivedEpgChannelCandidates(string? name)
    {
        var cleaned = CleanChannelNameForEpgLookup(name);
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            yield break;
        }

        yield return cleaned;
        var normalized = NormalizeEpgLookupKey(cleaned);
        if (normalized == "TV2")
        {
            yield return "tv2ude.dk";
            yield return "tv2.dk";
            yield return "TV 2";
        }
    }

    private static string CleanChannelNameForEpgLookup(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        var cleaned = name.Trim();
        var colonIndex = cleaned.IndexOf(':');
        if (colonIndex >= 0 && colonIndex <= 5 && colonIndex + 1 < cleaned.Length)
        {
            cleaned = cleaned[(colonIndex + 1)..].Trim();
        }

        cleaned = cleaned
            .Replace("|", " ", StringComparison.Ordinal)
            .Replace("_", " ", StringComparison.Ordinal)
            .Replace("-", " ", StringComparison.Ordinal);
        var parts = cleaned
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(part => !IsIgnoredEpgChannelNameToken(part))
            .ToList();
        return string.Join(' ', parts);
    }

    private static bool IsIgnoredEpgChannelNameToken(string token)
    {
        var normalized = NormalizeEpgLookupKey(token);
        return normalized is "HD" or "FHD" or "UHD" or "SD" or "4K" or "H265" or "HEVC";
    }

    private string? ResolveKnownEpgChannelId(string candidate, string? sourceKey)
    {
        var trimmed = candidate.Trim();
        if (trimmed.Length == 0)
        {
            return null;
        }

        var scopedCandidate = CreateScopedEpgKey(sourceKey, trimmed);
        if (_epgEntriesByChannel.ContainsKey(scopedCandidate))
        {
            return scopedCandidate;
        }

        if (_epgChannelAliases.TryGetValue(scopedCandidate, out var scopedAlias) && _epgEntriesByChannel.ContainsKey(scopedAlias))
        {
            return scopedAlias;
        }

        var normalized = NormalizeEpgLookupKey(trimmed);
        if (normalized.Length == 0)
        {
            return null;
        }

        return ResolveKnownEpgChannelIdByNormalizedCandidate(normalized, sourceKey);
    }

    private string? ResolveKnownEpgChannelIdByNormalizedCandidate(string normalized, string? sourceKey)
    {
        foreach (var key in _epgEntriesByChannel.Keys.Where(key => IsEpgKeyForSource(key, sourceKey)))
        {
            if (NormalizeEpgLookupKey(GetEpgChannelIdFromKey(key)) == normalized)
            {
                return key;
            }
        }

        foreach (var alias in _epgChannelAliases.Where(alias => IsEpgKeyForSource(alias.Key, sourceKey)))
        {
            if (NormalizeEpgLookupKey(GetEpgChannelIdFromKey(alias.Key)) == normalized && _epgEntriesByChannel.ContainsKey(alias.Value))
            {
                return alias.Value;
            }
        }

        return null;
    }

    private static string NormalizeEpgLookupKey(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var ch in value.Trim().ToUpperInvariant())
        {
            if (char.IsLetterOrDigit(ch))
            {
                builder.Append(ch);
            }
        }
        return builder.ToString();
    }

    private void RenameSelectedFavorite()
    {
        var selected = GetSelectedFavoriteForEditing();
        if (selected is null)
        {
            return;
        }

        var input = PromptForText("Omdøb favorit", "Nyt navn:", selected.Name);
        if (string.IsNullOrWhiteSpace(input))
        {
            return;
        }

        var index = FindFavoriteIndex(selected);
        if (index < 0)
        {
            return;
        }

        _favorites[index] = selected with
        {
            Name = input.Trim(),
            OriginalName = GetOriginalFavoriteName(selected)
        };
        _ = RefreshFavoritesGridAsync();
        SaveState();
    }

    private void MoveSelectedFavorite(int delta)
    {
        var selected = GetSelectedFavoriteForEditing();
        if (selected is null)
        {
            return;
        }

        var index = FindFavoriteIndex(selected);
        if (index < 0)
        {
            return;
        }

        var isEpgFavorite = selected.ItemType == PlaylistItemType.Live || selected.ItemType == PlaylistItemType.Favorite;
        var newIndex = index + delta;
        if (isEpgFavorite)
        {
            while (newIndex >= 0 && newIndex < _favorites.Count)
            {
                var candidate = _favorites[newIndex];
                if ((candidate.ItemType == PlaylistItemType.Live || candidate.ItemType == PlaylistItemType.Favorite)
                    && candidate.FavoriteListIndex == selected.FavoriteListIndex)
                {
                    break;
                }

                newIndex += delta;
            }
        }

        if (newIndex < 0 || newIndex >= _favorites.Count)
        {
            return;
        }

        var targetIndex = delta > 0 ? Math.Min(_favorites.Count - 1, newIndex + 1) : newIndex;
        MoveFavoriteToIndex(index, targetIndex);
    }

    private IEnumerable<PlaylistItem> GetScopedFavorites()
    {
        return _favorites.Where(x => ActiveFavoritesTab switch
        {
            "Film" => x.ItemType == PlaylistItemType.Movie,
            "Serier" => x.ItemType == PlaylistItemType.Series,
            _ => (x.ItemType == PlaylistItemType.Live || x.ItemType == PlaylistItemType.Favorite) && x.FavoriteListIndex == _activeChannelFavoriteList
        });
    }

    private int FindFavoriteIndex(PlaylistItem item)
    {
        return _favorites.FindIndex(x => IsSamePlaylistItem(x, item)
            && x.Name == item.Name
            && (!IsChannelFavorite(item) || x.FavoriteListIndex == item.FavoriteListIndex));
    }

    private int GetFavoriteGlobalInsertionIndex(IReadOnlyList<PlaylistItem> scopedFavorites, int scopedInsertIndex)
    {
        if (scopedFavorites.Count == 0)
        {
            return _favorites.Count;
        }

        if (scopedInsertIndex <= 0)
        {
            return FindFavoriteIndex(scopedFavorites[0]);
        }

        if (scopedInsertIndex >= scopedFavorites.Count)
        {
            var lastScopedIndex = FindFavoriteIndex(scopedFavorites[^1]);
            return lastScopedIndex < 0 ? _favorites.Count : lastScopedIndex + 1;
        }

        var targetIndex = FindFavoriteIndex(scopedFavorites[scopedInsertIndex]);
        return targetIndex < 0 ? _favorites.Count : targetIndex;
    }

    private void MoveFavoriteToIndex(int sourceIndex, int targetIndex)
    {
        if (sourceIndex < 0 || sourceIndex >= _favorites.Count || targetIndex < 0 || targetIndex > _favorites.Count || sourceIndex == targetIndex || sourceIndex + 1 == targetIndex)
        {
            return;
        }

        var movingItem = _favorites[sourceIndex];
        _favorites.RemoveAt(sourceIndex);
        if (targetIndex > sourceIndex)
        {
            targetIndex--;
        }

        targetIndex = Math.Max(0, Math.Min(_favorites.Count, targetIndex));
        _favorites.Insert(targetIndex, movingItem);
        _selectedFavoriteTimelineItem = movingItem;
        _ = RefreshFavoritesGridAsync();
        SaveState();
    }

    private void RemoveSelectedFavorite()
    {
        var selected = GetSelectedFavoriteForEditing();
        if (selected is null)
        {
            return;
        }

        var index = FindFavoriteIndex(selected);
        if (index < 0)
        {
            return;
        }

        var imageKey = GetFavoriteImageKey(selected);
        _favoriteChannelImages.Remove(imageKey);
        DisposeFavoriteChannelImageCache(imageKey);
        _favorites.RemoveAt(index);
        _selectedFavoriteTimelineItem = null;
        _ = RefreshFavoritesGridAsync();
        SaveState();
    }


    private void ClearFavoritesByType(string label, Predicate<PlaylistItem> predicate)
    {
        var favoritesToRemove = _favorites.Where(item => predicate(item)).ToList();
        if (favoritesToRemove.Count == 0)
        {
            ShowAppMessage($"Der er ingen {label} i favoritter.", "Ryd favoritter", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var result = ShowConfirmationDialog(
            $"Vil du fjerne alle {label} fra favoritter?\n\nDette fjerner {favoritesToRemove.Count} favorit(ter).",
            "Ryd favoritter",
            MessageBoxButtons.YesNo);
        if (result != DialogResult.Yes)
        {
            return;
        }

        foreach (var favorite in favoritesToRemove)
        {
            var imageKey = GetFavoriteImageKey(favorite);
            _favoriteChannelImages.Remove(imageKey);
            DisposeFavoriteChannelImageCache(imageKey);
            if (IsChannelFavorite(favorite))
            {
                _favoriteEpgOverrides.Remove(favorite.ItemId);
            }
        }

        _favorites.RemoveAll(item => predicate(item));
        _selectedFavoriteTimelineItem = null;
        _ = RefreshFavoritesGridAsync();
        SaveState();
    }

    private static bool IsChannelFavorite(PlaylistItem item)
    {
        return item.ItemType is PlaylistItemType.Live or PlaylistItemType.Favorite;
    }


    private List<FavoriteEpgAssignment> BuildFavoriteEpgAssignments()
    {
        var assignments = new List<FavoriteEpgAssignment>();
        for (var i = 0; i < _favorites.Count; i++)
        {
            var favorite = _favorites[i];
            if (!_favoriteEpgOverrides.TryGetValue(favorite.ItemId, out var epgChannelId) || string.IsNullOrWhiteSpace(epgChannelId))
            {
                continue;
            }

            assignments.Add(new FavoriteEpgAssignment
            {
                Index = i,
                ItemId = favorite.ItemId,
                Name = favorite.Name,
                Url = favorite.Url,
                ItemType = favorite.ItemType,
                EpgChannelId = epgChannelId
            });
        }

        return assignments;
    }

    private void ApplyFavoriteEpgAssignments(IReadOnlyList<PlaylistItem> importedFavorites, IReadOnlyList<FavoriteEpgAssignment>? assignments)
    {
        if (assignments is null || assignments.Count == 0)
        {
            return;
        }

        foreach (var assignment in assignments.Where(x => !string.IsNullOrWhiteSpace(x.EpgChannelId)))
        {
            var favorite = importedFavorites.FirstOrDefault(item => IsFavoriteEpgAssignmentMatch(item, assignment));
            if (favorite is null && assignment.Index >= 0 && assignment.Index < importedFavorites.Count)
            {
                var indexedFavorite = importedFavorites[assignment.Index];
                if (indexedFavorite.ItemType == assignment.ItemType)
                {
                    favorite = indexedFavorite;
                }
            }

            if (favorite is not null)
            {
                _favoriteEpgOverrides[favorite.ItemId] = assignment.EpgChannelId!;
            }
        }
    }

    private static bool IsFavoriteEpgAssignmentMatch(PlaylistItem item, FavoriteEpgAssignment assignment)
    {
        if (item.ItemType != assignment.ItemType)
        {
            return false;
        }

        if (assignment.ItemId > 0 && item.ItemId == assignment.ItemId)
        {
            return true;
        }

        return string.Equals(item.Url, assignment.Url, StringComparison.OrdinalIgnoreCase)
            || (string.Equals(item.Name, assignment.Name, StringComparison.OrdinalIgnoreCase)
                && string.Equals(item.Url, assignment.Url, StringComparison.OrdinalIgnoreCase));
    }

    private void ExportFavorites()
    {
        if (_favorites.Count == 0)
        {
            ShowAppMessage("Der er ingen favoritter at eksportere.", "Eksporter favoritter", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Eksporter favoritter",
            Filter = "Favoritter JSON (*.json)|*.json|Alle filer (*.*)|*.*",
            FileName = $"IPTV-favoritter-{DateTime.Now:yyyyMMdd-HHmm}.json",
            AddExtension = true,
            DefaultExt = "json"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var export = new FavoritesExport
        {
            ExportedAtUtc = DateTime.UtcNow,
            Favorites = _favorites.ToList(),
            FavoriteEpgOverrides = _favoriteEpgOverrides.ToDictionary(x => x.Key, x => x.Value),
            FavoriteEpgAssignments = BuildFavoriteEpgAssignments(),
            FavoriteChannelImages = _favoriteChannelImages.ToDictionary(x => x.Key, x => x.Value)
        };

        try
        {
            var json = JsonSerializer.Serialize(export, JsonWriteOptions);
            File.WriteAllText(dialog.FileName, json);
            ShowTemporaryStatus("Favoritter eksporteret.", 5000);
        }
        catch (Exception ex)
        {
            ShowAppMessage($"Favoritterne kunne ikke eksporteres.\n\n{ex.Message}", "Eksporter favoritter", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ImportFavorites()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Importer favoritter",
            Filter = "Favoritter JSON (*.json)|*.json|Alle filer (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        FavoritesExport? import;
        try
        {
            var json = File.ReadAllText(dialog.FileName);
            try
            {
                import = JsonSerializer.Deserialize<FavoritesExport>(json);
            }
            catch (JsonException)
            {
                var favorites = JsonSerializer.Deserialize<List<PlaylistItem>>(json);
                import = new FavoritesExport { Favorites = favorites };
            }
        }
        catch (Exception ex)
        {
            ShowAppMessage($"Filen kunne ikke læses som en favorit-eksport.\n\n{ex.Message}", "Importer favoritter", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        import ??= new FavoritesExport();
        var importedFavorites = import.Favorites?
            .Where(item => !string.IsNullOrWhiteSpace(item.Name) && !string.IsNullOrWhiteSpace(item.Url))
            .ToList() ?? [];
        if (importedFavorites.Count == 0)
        {
            ShowAppMessage("Filen indeholder ingen gyldige favoritter.", "Importer favoritter", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var result = ShowConfirmationDialog(
            $"Importer {importedFavorites.Count} favoritter?\n\nDette erstatter den nuværende Favoritter-fane.",
            "Importer favoritter",
            MessageBoxButtons.YesNo);
        if (result != DialogResult.Yes)
        {
            return;
        }

        _favorites.Clear();
        _favorites.AddRange(importedFavorites);
        _favoriteEpgOverrides.Clear();
        if (import.FavoriteEpgOverrides is not null)
        {
            var importedIds = importedFavorites.Select(x => x.ItemId).ToHashSet();
            foreach (var pair in import.FavoriteEpgOverrides)
            {
                if (importedIds.Contains(pair.Key) && !string.IsNullOrWhiteSpace(pair.Value))
                {
                    _favoriteEpgOverrides[pair.Key] = pair.Value;
                }
            }
        }

        ApplyFavoriteEpgAssignments(importedFavorites, import.FavoriteEpgAssignments);
        _favoriteChannelImages.Clear();
        ClearFavoriteChannelImageCache();
        if (import.FavoriteChannelImages is not null)
        {
            var importedImageKeys = importedFavorites.Select(GetFavoriteImageKey).ToHashSet(StringComparer.Ordinal);
            foreach (var pair in import.FavoriteChannelImages)
            {
                if (importedImageKeys.Contains(pair.Key) && !string.IsNullOrWhiteSpace(pair.Value?.ImagePngBase64))
                {
                    _favoriteChannelImages[pair.Key] = pair.Value;
                }
            }
        }

        _epgCache.Clear();
        _favoriteCurrentProgramTitleCache.Clear();
        _selectedFavoriteTimelineItem = null;
        SaveState();
        _ = RefreshFavoritesGridAsync();
        ShowTemporaryStatus("Favoritter importeret.", 5000);
    }

    private void ExportStreamingAndTvGuideSettings()
    {
        var profiles = GetPlaylistProfiles().ToList();
        if (profiles.Count == 0 && _tvGuideSources.Count == 0)
        {
            ShowAppMessage("Der er ingen streamingtjenester eller TV-Guides at eksportere.", "Eksportér indstillinger", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Eksportér streamingtjenester og TV-Guide",
            Filter = "Stream indstillinger JSON (*.json)|*.json|Alle filer (*.*)|*.*",
            FileName = $"Stream-indstillinger-{DateTime.Now:yyyyMMdd-HHmm}.json",
            AddExtension = true,
            DefaultExt = "json"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var export = new StreamingSettingsExport
        {
            ExportedAtUtc = DateTime.UtcNow,
            Profiles = profiles.Select(CreateSavedProfile).ToList(),
            TvGuideSources = _tvGuideSources.Select(CreateSavedTvGuideSource).ToList()
        };

        try
        {
            var json = JsonSerializer.Serialize(export, JsonWriteOptions);
            File.WriteAllText(dialog.FileName, json);
            ShowTemporaryStatus("Indstillinger eksporteret.", 5000);
        }
        catch (Exception ex)
        {
            ShowAppMessage($"Indstillingerne kunne ikke eksporteres.\n\n{ex.Message}", "Eksportér indstillinger", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ImportStreamingAndTvGuideSettings()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Importér streamingtjenester og TV-Guide",
            Filter = "Stream indstillinger JSON (*.json)|*.json|Alle filer (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        StreamingSettingsExport? import;
        try
        {
            var json = File.ReadAllText(dialog.FileName);
            import = JsonSerializer.Deserialize<StreamingSettingsExport>(json);
        }
        catch (Exception ex)
        {
            ShowAppMessage($"Filen kunne ikke læses som en indstillingseksport.\n\n{ex.Message}", "Importér indstillinger", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        import ??= new StreamingSettingsExport();
        var importedTvGuides = import.TvGuideSources?
            .Select(CreateTvGuideSource)
            .Where(source => source.Urls.Count > 0)
            .ToList() ?? [];
        var importedProfiles = import.Profiles?
            .Where(profile => HasImportablePlaylistCredentials(profile))
            .ToList() ?? [];

        if (importedTvGuides.Count == 0 && importedProfiles.Count == 0)
        {
            ShowAppMessage("Filen indeholder ingen gyldige streamingtjenester eller TV-Guides.", "Importér indstillinger", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var originalTvGuideSources = _tvGuideSources.ToList();
        var originalProfiles = _playlistProfiles.ToList();
        var originalActiveProfile = _activeProfile;

        ImportTvGuideSources(importedTvGuides);
        var allowedTvGuideUrls = GetSavedTvGuideUrls();
        var addedProfiles = 0;
        var overwrittenProfiles = 0;
        var skippedProfiles = 0;

        if (_playlistProfiles.Count == 0 && _activeProfile is not null)
        {
            _playlistProfiles.Add(_activeProfile);
        }

        foreach (var savedProfile in importedProfiles)
        {
            var importedProfile = CreatePlaylistProfile(savedProfile, allowedTvGuideUrls);
            var existingIndex = _playlistProfiles.FindIndex(existing => IsSamePlaylistCredentials(existing, importedProfile));
            if (existingIndex >= 0)
            {
                var result = ShowConfirmationDialog(
                    $"Streamingtjenesten \"{_playlistProfiles[existingIndex].Name}\" findes allerede.\n\nVil du overskrive den med \"{importedProfile.Name}\"?",
                    "Importér indstillinger",
                    MessageBoxButtons.YesNoCancel);
                if (result == DialogResult.Cancel)
                {
                    RestoreImportedStreamingSettings(originalTvGuideSources, originalProfiles, originalActiveProfile);
                    return;
                }

                if (result != DialogResult.Yes)
                {
                    skippedProfiles++;
                    continue;
                }

                _playlistProfiles[existingIndex] = importedProfile;
                overwrittenProfiles++;
            }
            else
            {
                _playlistProfiles.Add(importedProfile);
                addedProfiles++;
            }
        }

        SyncActiveProfile();
        ClearEpgData();
        SaveState();
        ShowTemporaryStatus($"Indstillinger importeret. Tilføjet: {addedProfiles}, overskrevet: {overwrittenProfiles}, sprunget over: {skippedProfiles}.", 7000);
    }

    private void RestoreImportedStreamingSettings(
        IReadOnlyList<TvGuideSource> tvGuideSources,
        IReadOnlyList<PlaylistProfile> profiles,
        PlaylistProfile? activeProfile)
    {
        _tvGuideSources.Clear();
        _tvGuideSources.AddRange(tvGuideSources);
        _playlistProfiles.Clear();
        _playlistProfiles.AddRange(profiles);
        _activeProfile = activeProfile;
    }

    private void ImportTvGuideSources(IEnumerable<TvGuideSource> importedSources)
    {
        foreach (var importedSource in importedSources)
        {
            var source = importedSource with
            {
                Name = string.IsNullOrWhiteSpace(importedSource.Name)
                    ? GetShortDisplayUrl(importedSource.Urls.First())
                    : importedSource.Name.Trim(),
                Urls = importedSource.Urls
                    .Where(url => !string.IsNullOrWhiteSpace(url))
                    .Select(url => url.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList()
            };

            if (source.Urls.Count == 0)
            {
                continue;
            }

            _tvGuideSources.RemoveAll(existing =>
                string.Equals(existing.Name, source.Name, StringComparison.OrdinalIgnoreCase)
                || existing.Urls.Any(url => source.Urls.Contains(url, StringComparer.OrdinalIgnoreCase)));
            _tvGuideSources.Add(source);
        }
    }

    private PlaylistProfile CreatePlaylistProfile(SavedProfile profile, IReadOnlySet<string> allowedTvGuideUrls)
    {
        IEnumerable<string> savedEpgUrls = profile.EpgUrls is { Count: > 0 }
            ? profile.EpgUrls
            : string.IsNullOrWhiteSpace(profile.EpgUrl) ? Array.Empty<string>() : new[] { profile.EpgUrl! };
        var epgUrls = savedEpgUrls
            .Where(url => !string.IsNullOrWhiteSpace(url))
            .Select(url => url.Trim())
            .Where(url => allowedTvGuideUrls.Contains(url))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new PlaylistProfile(
            profile.Name ?? "Liste",
            profile.SourceType ?? PlaylistSourceType.Xtream,
            profile.ServerUrl ?? string.Empty,
            profile.Username ?? string.Empty,
            profile.Password ?? string.Empty,
            profile.M3uUrl ?? string.Empty,
            epgUrls,
            profile.IncludeChannels ?? true,
            profile.IncludeMovies ?? true,
            profile.IncludeSeries ?? true);
    }

    private static bool HasImportablePlaylistCredentials(SavedProfile profile)
    {
        var sourceType = profile.SourceType ?? PlaylistSourceType.Xtream;
        return sourceType == PlaylistSourceType.M3U
            ? !string.IsNullOrWhiteSpace(profile.M3uUrl)
            : !string.IsNullOrWhiteSpace(profile.ServerUrl) && !string.IsNullOrWhiteSpace(profile.Username);
    }

    private static bool IsSamePlaylistCredentials(PlaylistProfile left, PlaylistProfile right)
    {
        if (left.SourceType != right.SourceType)
        {
            return false;
        }

        return left.SourceType == PlaylistSourceType.M3U
            ? string.Equals(left.M3uUrl, right.M3uUrl, StringComparison.OrdinalIgnoreCase)
            : string.Equals(left.ServerUrl, right.ServerUrl, StringComparison.OrdinalIgnoreCase)
                && string.Equals(left.Username, right.Username, StringComparison.OrdinalIgnoreCase);
    }

    private static SavedTvGuideSource CreateSavedTvGuideSource(TvGuideSource source)
    {
        return new SavedTvGuideSource
        {
            Name = source.Name,
            Urls = source.Urls.ToList()
        };
    }

    private static TvGuideSource CreateTvGuideSource(SavedTvGuideSource source)
    {
        IEnumerable<string> sourceUrls = source.Urls is { Count: > 0 }
            ? source.Urls
            : string.IsNullOrWhiteSpace(source.Url) ? Array.Empty<string>() : new[] { source.Url! };
        var urls = sourceUrls
            .Where(url => !string.IsNullOrWhiteSpace(url))
            .Select(url => url.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new TvGuideSource(string.IsNullOrWhiteSpace(source.Name) ? string.Empty : source.Name!.Trim(), urls);
    }

    private PlaylistItem? GetSelectedFavoriteForEditing()
    {
        if (_selectedFavoriteTimelineItem is not null)
        {
            return _selectedFavoriteTimelineItem;
        }

        if (!_epgEnabled)
        {
            return _favoritesSimpleList.SelectedItem as PlaylistItem;
        }

        return _favoritesGrid.CurrentRow?.Tag as PlaylistItem;
    }

    private string? PromptForText(string title, string label, string initial)
    {
        using var form = new Form
        {
            Text = title,
            Width = 420,
            Height = 150,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false,
            MinimizeBox = false
        };

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1, Padding = new Padding(10) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var lbl = new Label { Text = label, Dock = DockStyle.Fill, AutoSize = true };
        var txt = new TextBox { Text = initial, Dock = DockStyle.Fill };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Width = 90 };
        var cancel = new Button { Text = "Annuller", DialogResult = DialogResult.Cancel, Width = 90 };
        buttons.Controls.Add(ok);
        buttons.Controls.Add(cancel);

        layout.Controls.Add(lbl, 0, 0);
        layout.Controls.Add(txt, 0, 1);
        layout.Controls.Add(buttons, 0, 2);
        form.Controls.Add(layout);
        form.AcceptButton = ok;
        form.CancelButton = cancel;
        CenterButtonTextRecursive(form);
        ApplyDialogTheme(form);

        return ShowInMainWindowDialog(form) == DialogResult.OK ? txt.Text : null;
    }


    private void UpdateFavoritesSimpleListItemHeight(IReadOnlyList<PlaylistItem> scopedFavorites)
    {
        var baseHeight = Math.Max(_favoritesSimpleList.Font.Height + 8, 28);
        if (_compactFavoritesView)
        {
            if (_favoritesSimpleList.ItemHeight != baseHeight)
            {
                _favoritesSimpleList.ItemHeight = baseHeight;
            }
            return;
        }

        var hasChannelImages = scopedFavorites.Any(HasFavoriteChannelImage);
        var programLineHeight = (int)Math.Ceiling(_favoritesSimpleList.Font.Height * 0.9f);
        var showProgramText = _showCurrentProgramInFavorites && ActiveFavoritesTab == "Kanaler";
        var programHeight = showProgramText ? (programLineHeight * 2) + 8 : baseHeight;
        var targetHeight = hasChannelImages
            ? (int)Math.Ceiling(Math.Max(Math.Max(baseHeight, programHeight), FavoriteChannelImageSize + 8) * 1.2)
            : Math.Max(baseHeight, programHeight);
        if (_favoritesSimpleList.ItemHeight != targetHeight)
        {
            _favoritesSimpleList.ItemHeight = targetHeight;
        }
    }

    private async Task RefreshFavoritesGridAsync(bool loadEpgDetails = true, bool rebuildTimeline = true)
    {
        var refreshVersion = ++_favoritesRefreshVersion;
        UpdateFavoritesViewMode();
        var scopedFavorites = GetScopedFavorites().ToList();
        var updateSimpleList = !_epgEnabled || _favoritesSimpleHost.Visible;
        var updateGrid = _favoritesGrid.Parent is not null;

        if (updateSimpleList)
        {
            if (ActiveFavoritesTab == "Serier" && _favoriteSeriesNavigationLevel > 0)
            {
                RefreshFavoriteSeriesNavigationList();
            }
            else
            {
                if (ActiveFavoritesTab != "Serier")
                {
                    ResetFavoriteSeriesNavigation();
                }

                SetBackButtonAvailable(_favoritesSeriesBackButton, false);
                UpdateFavoritesListHeaderVisibility();
                UpdateFavoritesSimpleListItemHeight(scopedFavorites);
                BindList(_favoritesSimpleList, scopedFavorites);
            }
        }

        if (updateGrid)
        {
            _favoritesGrid.SuspendLayout();
            try
            {
                _favoritesGrid.Rows.Clear();
                foreach (var item in scopedFavorites)
                {
                    if (refreshVersion != _favoritesRefreshVersion)
                    {
                        return;
                    }

                    var epg = string.Empty;
                    if (loadEpgDetails && HasPlaylistProfiles() && (item.ItemType == PlaylistItemType.Live || item.ItemType == PlaylistItemType.Favorite))
                    {
                        epg = await GetEpgTextAsync(item);
                        if (refreshVersion != _favoritesRefreshVersion)
                        {
                            return;
                        }
                    }

                    var row = _favoritesGrid.Rows[_favoritesGrid.Rows.Add(item.Name, epg)];
                    row.Tag = item;
                }
            }
            finally
            {
                _favoritesGrid.ResumeLayout();
            }
        }

        if (refreshVersion != _favoritesRefreshVersion)
        {
            return;
        }

        if (rebuildTimeline && _epgEnabled && ActiveFavoritesTab == "Kanaler")
        {
            if (!IsFavoriteTvGuideViewReady())
            {
                _statusLabel.Text = "TV-Guide indlæses...";
                _favoritesEpgHost.Visible = false;
                _favoritesSimpleHost.Visible = false;
            }

            if (loadEpgDetails && HasPlaylistProfiles())
            {
                try
                {
                    await EnsureEpgLoadedAsync();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex);
                    _statusLabel.Text = "TV-Guide ikke klar";
                    UpdateFavoritesViewMode();
                    return;
                }

                if (refreshVersion != _favoritesRefreshVersion)
                {
                    return;
                }
            }

            if (!IsFavoriteTvGuideViewReady())
            {
                _statusLabel.Text = "TV-Guide ikke klar";
                UpdateFavoritesViewMode();
                return;
            }

            UpdateFavoritesViewMode();
            BuildEpgTimelineSafely();
        }
    }

    private async Task<string> GetEpgTextAsync(PlaylistItem item)
    {
        if (!HasPlaylistProfiles())
        {
            return string.Empty;
        }

        await EnsureEpgLoadedAsync();
        if (!_epgLoadedFromUrl)
        {
            return "Ingen TV-Guide";
        }

        var channelId = ResolveEpgChannelId(item);
        var cacheKey = $"{item.SourceKey}:{item.ItemId}:{item.Name}:{channelId}:{_appTimeZoneId}:{_epgTimeOffsetHours}";
        if (_epgCache.TryGetValue(cacheKey, out var cached))
        {
            return cached;
        }
        if (string.IsNullOrWhiteSpace(channelId))
        {
            return "Ingen TV-Guide";
        }

        if (!_epgEntriesByChannel.TryGetValue(channelId, out var entries) || entries.Count == 0)
        {
            return "Ingen TV-Guide";
        }

        var targetDate = GetCurrentEpgTime().Date;
        var entry = entries
            .FirstOrDefault(x => GetEpgDisplayTime(x.StartUtc).Date == targetDate)
            ?? entries.FirstOrDefault(x => GetEpgDisplayTime(x.StartUtc).Date >= targetDate);

        if (entry is null)
        {
            return "Ingen TV-Guide";
        }

        var adjustedStart = GetEpgDisplayTime(entry.StartUtc);
        var adjustedEnd = GetEpgDisplayTime(entry.EndUtc);
        var epg = $"{FormatEpgDate(adjustedStart)} {adjustedStart:HH:mm}-{adjustedEnd:HH:mm} {entry.Title}";
        _epgCache[cacheKey] = epg;
        return epg;
    }

    private async Task EnsureEpgLoadedAsync(CancellationToken cancellationToken = default)
    {
        if (_epgLoadedFromUrl)
        {
            return;
        }

        var token = cancellationToken == default ? _appShutdownCancellation.Token : cancellationToken;
        ApplyEpgLoadResult(await LoadConfiguredEpgDataInBackgroundAsync(cancellationToken: token));
    }

    private Task<EpgLoadResult> LoadConfiguredEpgDataInBackgroundAsync(IReadOnlyList<EpgLoadProfile>? selectedProfiles = null, IProgress<int>? progress = null, CancellationToken cancellationToken = default)
    {
        var epgProfiles = selectedProfiles?.ToList() ?? GetEpgLoadProfilesForKeys(null).ToList();
        var token = cancellationToken == default ? _appShutdownCancellation.Token : cancellationToken;
        return Task.Run(async () => await LoadEpgDataAsync(epgProfiles, token, progress), token);
    }

    private static IReadOnlyList<string> GetEpgUrlsForProfile(PlaylistProfile profile)
    {
        return profile.EpgUrls
            .Select(url => url.Trim())
            .Where(url => !string.IsNullOrWhiteSpace(url))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static async Task<EpgLoadResult> LoadEpgDataAsync(IReadOnlyList<EpgLoadProfile> profiles, CancellationToken cancellationToken = default, IProgress<int>? progress = null)
    {
        var entriesByChannel = new Dictionary<string, List<EpgEntry>>(StringComparer.OrdinalIgnoreCase);
        var aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var totalFeeds = Math.Max(1, profiles.Sum(profile => profile.EpgUrls.Count));
        var processedFeeds = 0;
        progress?.Report(0);
        if (profiles.Count == 0)
        {
            progress?.Report(100);
            return new EpgLoadResult(entriesByChannel, aliases, false);
        }

        var maxConcurrency = Math.Min(Math.Max(1, Environment.ProcessorCount), 4);
        using var concurrency = new SemaphoreSlim(maxConcurrency);
        var profileTasks = profiles.Select(profile => LoadEpgProfileDataAsync(profile, concurrency, totalFeeds, () => Interlocked.Increment(ref processedFeeds), progress, cancellationToken)).ToList();
        var profileResults = await Task.WhenAll(profileTasks).ConfigureAwait(false);
        var loadedAnyFeed = false;

        foreach (var result in profileResults)
        {
            if (!result.LoadedProfileFeed)
            {
                continue;
            }

            loadedAnyFeed = true;
            foreach (var pair in result.EntriesByChannel)
            {
                entriesByChannel[pair.Key] = pair.Value;
            }

            foreach (var alias in result.ChannelAliases)
            {
                aliases[alias.Key] = alias.Value;
            }
        }

        progress?.Report(100);
        return new EpgLoadResult(entriesByChannel, aliases, loadedAnyFeed && entriesByChannel.Count > 0);
    }

    private static async Task<EpgProfileLoadResult> LoadEpgProfileDataAsync(
        EpgLoadProfile profile,
        SemaphoreSlim concurrency,
        int totalFeeds,
        Func<int> incrementProcessedFeeds,
        IProgress<int>? progress,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var profileEntriesByChannel = new Dictionary<string, List<EpgEntry>>(StringComparer.OrdinalIgnoreCase);
        var profileAliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var loadedProfileFeed = false;

        foreach (var epgUrl in profile.EpgUrls)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await concurrency.WaitAsync(cancellationToken).ConfigureAwait(false);
                try
                {
                    var xml = await DownloadEpgXmlAsync(SharedHttpClient, epgUrl, cancellationToken).ConfigureAwait(false);
                    var doc = XDocument.Parse(xml, LoadOptions.None);
                    AddEpgChannelAliases(doc, profileAliases);
                    AddEpgProgrammeEntries(doc, profileEntriesByChannel);
                    loadedProfileFeed = true;
                }
                finally
                {
                    concurrency.Release();
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                // Fortsæt med de øvrige TV-Guide-links, så ét ugyldigt feed ikke slår hele TV-Guiden fra.
            }
            finally
            {
                var processedFeeds = incrementProcessedFeeds();
                progress?.Report(Math.Min(99, processedFeeds * 100 / totalFeeds));
            }
        }

        if (!loadedProfileFeed)
        {
            return new EpgProfileLoadResult(
                new Dictionary<string, List<EpgEntry>>(StringComparer.OrdinalIgnoreCase),
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase),
                false);
        }

        var entriesByChannel = new Dictionary<string, List<EpgEntry>>(StringComparer.OrdinalIgnoreCase);
        var aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var visibleEpgChannelIds = profileEntriesByChannel.Keys
            .Where(key => IsEpgChannelVisibleForProfile(key, profileAliases, profile.VisibleChannelLookupKeys, profile.FilterToVisibleChannels))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var key in visibleEpgChannelIds)
        {
            entriesByChannel[CreateScopedEpgKey(profile.SourceKey, key)] = DeduplicateEpgEntries(profileEntriesByChannel[key]);
        }

        foreach (var alias in profileAliases.Where(alias => visibleEpgChannelIds.Contains(alias.Value)))
        {
            aliases[CreateScopedEpgKey(profile.SourceKey, alias.Key)] = CreateScopedEpgKey(profile.SourceKey, alias.Value);
        }

        return new EpgProfileLoadResult(entriesByChannel, aliases, true);
    }

    private static bool IsEpgChannelVisibleForProfile(string channelId, IReadOnlyDictionary<string, string> aliases, IReadOnlySet<string> visibleChannelLookupKeys, bool filterToVisibleChannels)
    {
        if (!filterToVisibleChannels)
        {
            return true;
        }

        if (visibleChannelLookupKeys.Count == 0)
        {
            return false;
        }

        if (visibleChannelLookupKeys.Contains(NormalizeEpgLookupKey(channelId)))
        {
            return true;
        }

        return aliases.Any(alias =>
            string.Equals(alias.Value, channelId, StringComparison.OrdinalIgnoreCase)
            && visibleChannelLookupKeys.Contains(NormalizeEpgLookupKey(alias.Key)));
    }

    private void ApplyEpgLoadResult(EpgLoadResult result, IReadOnlySet<string>? refreshedSourceKeys = null)
    {
        if (refreshedSourceKeys is null)
        {
            _epgEntriesByChannel.Clear();
            _epgChannelAliases.Clear();
        }
        else
        {
            foreach (var key in _epgEntriesByChannel.Keys.Where(key => IsScopedKeyForAnySource(key, refreshedSourceKeys)).ToList())
            {
                _epgEntriesByChannel.Remove(key);
            }

            foreach (var key in _epgChannelAliases.Keys.Where(key => IsScopedKeyForAnySource(key, refreshedSourceKeys)).ToList())
            {
                _epgChannelAliases.Remove(key);
            }
        }

        foreach (var pair in result.EntriesByChannel)
        {
            _epgEntriesByChannel[pair.Key] = DeduplicateEpgEntries(pair.Value);
        }

        foreach (var pair in result.ChannelAliases)
        {
            _epgChannelAliases[pair.Key] = pair.Value;
        }

        _epgLoadedFromUrl = result.LoadedFromUrl || _epgEntriesByChannel.Count > 0;
    }

    private static bool IsScopedKeyForAnySource(string key, IReadOnlySet<string> sourceKeys)
    {
        return TrySplitScopedEpgKey(key, out var sourceKey, out _)
            && sourceKey is not null
            && sourceKeys.Contains(sourceKey);
    }

    private static async Task<string> DownloadEpgXmlAsync(HttpClient client, string epgUrl, CancellationToken cancellationToken = default)
    {
        var bytes = await client.GetByteArrayAsync(epgUrl, cancellationToken);
        if (bytes.Length >= 2 && bytes[0] == 0x1f && bytes[1] == 0x8b)
        {
            using var compressed = new MemoryStream(bytes);
            using var gzip = new GZipStream(compressed, CompressionMode.Decompress);
            using var decompressed = new MemoryStream();
            await gzip.CopyToAsync(decompressed, cancellationToken);
            bytes = decompressed.ToArray();
        }

        return Encoding.UTF8.GetString(bytes);
    }

    private static void AddEpgChannelAliases(XDocument doc, Dictionary<string, string> aliases)
    {
        foreach (var channelElement in doc.Descendants().Where(element => element.Name.LocalName == "channel"))
        {
            var id = channelElement.Attribute("id")?.Value?.Trim();
            if (string.IsNullOrWhiteSpace(id))
            {
                continue;
            }

            aliases[id] = id;
            foreach (var displayName in channelElement.Elements().Where(element => element.Name.LocalName == "display-name"))
            {
                var alias = displayName.Value.Trim();
                if (!string.IsNullOrWhiteSpace(alias))
                {
                    aliases[alias] = id;
                }
            }
        }
    }

    private static string CreateScopedEpgKey(string? sourceKey, string channelId)
    {
        var trimmedChannelId = channelId.Trim();
        return string.IsNullOrWhiteSpace(sourceKey)
            ? trimmedChannelId
            : $"{sourceKey}{EpgSourceKeySeparator}{trimmedChannelId}";
    }

    private static bool TrySplitScopedEpgKey(string key, out string? sourceKey, out string channelId)
    {
        var separatorIndex = key.IndexOf(EpgSourceKeySeparator, StringComparison.Ordinal);
        if (separatorIndex < 0)
        {
            sourceKey = null;
            channelId = key;
            return false;
        }

        sourceKey = key[..separatorIndex];
        channelId = key[(separatorIndex + EpgSourceKeySeparator.Length)..];
        return true;
    }

    private static bool IsEpgKeyForSource(string key, string? sourceKey)
    {
        if (string.IsNullOrWhiteSpace(sourceKey))
        {
            return !TrySplitScopedEpgKey(key, out _, out _);
        }

        return TrySplitScopedEpgKey(key, out var keySource, out _)
            && string.Equals(keySource, sourceKey, StringComparison.OrdinalIgnoreCase);
    }

    private static string GetEpgChannelIdFromKey(string key)
    {
        TrySplitScopedEpgKey(key, out _, out var channelId);
        return channelId;
    }

    private static List<EpgEntry> DeduplicateEpgEntries(IEnumerable<EpgEntry> entries)
    {
        return entries
            .GroupBy(
                entry => new
                {
                    entry.StartUtc,
                    entry.EndUtc,
                    Title = NormalizeEpgEntryTitle(entry.Title)
                })
            .Select(group => group.First())
            .OrderBy(entry => entry.StartUtc)
            .ThenBy(entry => entry.EndUtc)
            .ThenBy(entry => entry.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private static string NormalizeEpgEntryTitle(string title)
    {
        return string.Join(' ', title.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            .Trim()
            .ToUpperInvariant();
    }

    private static void AddEpgProgrammeEntries(XDocument doc, Dictionary<string, List<EpgEntry>> entriesByChannel)
    {
        var nowUtc = DateTime.UtcNow;
        var minRelevantUtc = nowUtc.AddHours(-2);
        var maxRelevantUtc = nowUtc.AddHours(24);
        foreach (var programme in doc.Descendants().Where(element => element.Name.LocalName == "programme"))
        {
            var channel = programme.Attribute("channel")?.Value?.Trim();
            var startRaw = programme.Attribute("start")?.Value;
            var stopRaw = programme.Attribute("stop")?.Value;
            var title = programme.Elements().FirstOrDefault(element => element.Name.LocalName == "title")?.Value.Trim();
            if (string.IsNullOrWhiteSpace(channel) || string.IsNullOrWhiteSpace(startRaw) || string.IsNullOrWhiteSpace(title))
            {
                continue;
            }

            if (!TryParseXmltvTime(startRaw, out var startUtc))
            {
                continue;
            }

            var endUtc = startUtc.AddMinutes(30);
            if (!string.IsNullOrWhiteSpace(stopRaw) && TryParseXmltvTime(stopRaw, out var parsedStop) && parsedStop > startUtc)
            {
                endUtc = parsedStop;
            }

            if (endUtc < minRelevantUtc || startUtc > maxRelevantUtc)
            {
                continue;
            }

            if (!entriesByChannel.TryGetValue(channel, out var list))
            {
                list = [];
                entriesByChannel[channel] = list;
            }
            list.Add(new EpgEntry(startUtc, endUtc, title));
        }
    }

    private void BuildEpgTimelineSafely()
    {
        if (IsDisposed || Disposing)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvokeIfReady(BuildEpgTimelineSafely);
            return;
        }

        try
        {
            BuildEpgTimeline();
        }
        catch (ObjectDisposedException ex)
        {
            Debug.WriteLine(ex);
        }
        catch (InvalidOperationException ex)
        {
            Debug.WriteLine(ex);
            BuildEpgTimelinePlaceholder("TV-Guide ikke klar");
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            BuildEpgTimelinePlaceholder("TV-Guide ikke klar");
        }
    }

    private void BuildEpgTimelinePlaceholder(string message)
    {
        try
        {
            _epgChannelRows.Controls.Clear();
            _epgProgramRows.Controls.Clear();

            const int rowHeight = 64;
            const int placeholderWidth = 1200;
            _epgRowHeight = rowHeight;
            _epgPixelsPerMinute = 4;
            _epgTimelineStartUtc = GetCurrentEpgTime();
            _epgNowLineX = 0;

            var liveFavorites = _favorites
                .Where(x => x.ItemType == PlaylistItemType.Live || x.ItemType == PlaylistItemType.Favorite)
                .ToList();
            var channelLabelWidth = MeasureFavoriteTimelineChannelLabelWidth(liveFavorites);
            ApplyFavoriteTimelineChannelLabelWidth(channelLabelWidth);

            if (liveFavorites.Count == 0)
            {
                _epgVisibleRowCount = 1;
                _epgChannelRows.Controls.Add(new Label
                {
                    Text = L("Favoritter", "Favorites"),
                    Width = channelLabelWidth,
                    Height = rowHeight,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(8, 0, 0, 0)
                });
                _epgProgramRows.Controls.Add(CreateEpgPlaceholderRow(message, placeholderWidth, rowHeight));
            }
            else
            {
                _epgVisibleRowCount = liveFavorites.Count;
                foreach (var favorite in liveFavorites)
                {
                    _epgChannelRows.Controls.Add(CreateFavoriteChannelLabel(favorite, channelLabelWidth));
                    _epgProgramRows.Controls.Add(CreateEpgPlaceholderRow(message, placeholderWidth, rowHeight));
                }
            }

            _epgProgramRows.Width = placeholderWidth;
            _epgChannelRows.Height = _epgVisibleRowCount * rowHeight;
            _epgProgramRows.Height = _epgVisibleRowCount * rowHeight;
            _epgTimelineContent.Height = _epgVisibleRowCount * rowHeight;
            _epgTimelineContent.Width = placeholderWidth + 20;
            ConfigureTimelineScrollBar(placeholderWidth, true);
            ConfigureVerticalScroll();
            _epgTimelineScroll.Invalidate();
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
        }
    }

    private static Control CreateEpgPlaceholderRow(string message, int width, int height)
    {
        var rowHost = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoSize = false,
            Width = width,
            Height = height,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        rowHost.Controls.Add(new Label
        {
            Text = message,
            Width = width,
            Height = height,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(8, 0, 0, 0)
        });
        return rowHost;
    }

    private void BuildEpgTimeline()
    {
        if (_isBuildingEpgTimeline)
        {
            return;
        }

        _isBuildingEpgTimeline = true;
        _epgChannelRows.SuspendLayout();
        _epgProgramRows.SuspendLayout();
        _epgTimelineContent.SuspendLayout();
        try
        {
        _epgChannelRows.Controls.Clear();
        _epgProgramRows.Controls.Clear();

        const int rowHeight = 64;
        const int windowMinutes = 24 * 60;
        _epgRowHeight = rowHeight;
        _epgPixelsPerMinute = 4;
        var axisWidth = windowMinutes * _epgPixelsPerMinute;

        var nowEpgTime = GetCurrentEpgTime();
        var windowStartUtc = nowEpgTime.Date;
        var windowEndUtc = windowStartUtc.AddMinutes(windowMinutes);
        _epgTimelineStartUtc = windowStartUtc;
        _epgNowLineX = 0;

        _selectedFavoriteTimelineItem = null;

        var liveFavorites = _favorites.Where(x => x.ItemType == PlaylistItemType.Live || x.ItemType == PlaylistItemType.Favorite).ToList();
        if (!_epgLoadedFromUrl)
        {
            BuildEpgTimelinePlaceholder("TV-Guide ikke klar");
            return;
        }

        var channelLabelWidth = MeasureFavoriteTimelineChannelLabelWidth(liveFavorites);
        ApplyFavoriteTimelineChannelLabelWidth(channelLabelWidth);
        _epgVisibleRowCount = liveFavorites.Count;
        foreach (var favorite in liveFavorites)
        {
            var rowHost = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = false,
                Width = axisWidth,
                Height = rowHeight,
                Margin = new Padding(0),
                Padding = new Padding(0),
                Tag = favorite,
                Cursor = Cursors.Default
            };
            rowHost.MouseDoubleClick += async (_, e) =>
            {
                if (e.Button != MouseButtons.Left)
                {
                    return;
                }

                await PlayFavoriteAsync(favorite);
            };
            rowHost.MouseDown += (_, e) =>
            {
                if (e.Button == MouseButtons.Right || e.Button == MouseButtons.Left)
                {
                    SelectFavoriteTimelineItem(favorite);
                }
            };
            rowHost.ContextMenuStrip = _favoriteTimelineContextMenu;

            var channelId = ResolveEpgChannelId(favorite);
            if (string.IsNullOrWhiteSpace(channelId) || !_epgEntriesByChannel.TryGetValue(channelId, out var entries))
            {
                var channelLabelNoEpg = CreateFavoriteChannelLabel(favorite, channelLabelWidth);
                _epgChannelRows.Controls.Add(channelLabelNoEpg);
                rowHost.Controls.Add(new Label { Text = _epgLoadedFromUrl ? "Ingen TV-Guide" : "TV-Guide ikke klar", Width = axisWidth, Height = rowHeight, TextAlign = ContentAlignment.MiddleLeft });
                _epgProgramRows.Controls.Add(rowHost);
                continue;
            }

            var channelLabel = CreateFavoriteChannelLabel(favorite, channelLabelWidth);
            _epgChannelRows.Controls.Add(channelLabel);

            var dayEntries = entries
                .Where(x => GetEpgDisplayTime(x.EndUtc) > windowStartUtc && GetEpgDisplayTime(x.StartUtc) < windowEndUtc)
                .OrderBy(x => x.StartUtc)
                .ToList();

            if (dayEntries.Count == 0)
            {
                rowHost.Controls.Add(new Label { Text = _epgLoadedFromUrl ? "Ingen TV-Guide" : "TV-Guide ikke klar", Width = axisWidth, Height = rowHeight, TextAlign = ContentAlignment.MiddleLeft });
                _epgProgramRows.Controls.Add(rowHost);
                continue;
            }

            var currentX = 0;
            foreach (var entry in dayEntries)
            {
                var adjustedStart = GetEpgDisplayTime(entry.StartUtc);
                var adjustedEnd = GetEpgDisplayTime(entry.EndUtc);
                var clippedStart = adjustedStart < windowStartUtc ? windowStartUtc : adjustedStart;
                var clippedEnd = adjustedEnd > windowEndUtc ? windowEndUtc : adjustedEnd;
                var startMinutes = Math.Max(0, (int)Math.Round((clippedStart - windowStartUtc).TotalMinutes));
                var endMinutes = Math.Min(windowMinutes, (int)Math.Round((clippedEnd - windowStartUtc).TotalMinutes));
                var gap = Math.Max(0, (startMinutes * _epgPixelsPerMinute) - currentX);
                if (gap > 0)
                {
                    rowHost.Controls.Add(new Panel { Width = gap, Height = rowHeight, Margin = new Padding(0) });
                    currentX += gap;
                }

                var minutes = Math.Max(1, (int)Math.Round((clippedEnd - clippedStart).TotalMinutes));
                var width = Math.Max(1, minutes * _epgPixelsPerMinute);
                var isCurrentProgram = adjustedStart <= nowEpgTime && adjustedEnd > nowEpgTime;
                var box = new Panel
                {
                    Width = width,
                    Height = rowHeight,
                    BorderStyle = BorderStyle.FixedSingle,
                    Margin = new Padding(0),
                    BackColor = isCurrentProgram ? Color.FromArgb(19, 76, 34) : Color.Transparent
                };
                var text = new Label
                {
                    Dock = DockStyle.Fill,
                    Text = $"{FormatEpgDate(adjustedStart)} {adjustedStart:HH:mm}-{adjustedEnd:HH:mm}\n{entry.Title}",
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(4)
                };
                var recordingKey = CreateRecordingKey(favorite, entry, entry.StartUtc, entry.EndUtc);
                var recordingMenu = CreateEpgRecordingContextMenu(favorite, entry, entry.StartUtc, entry.EndUtc, recordingKey);
                box.ContextMenuStrip = recordingMenu;
                text.ContextMenuStrip = recordingMenu;
                var tooltipText = $"{FormatEpgDate(adjustedStart)} {adjustedStart:HH:mm}-{adjustedEnd:HH:mm} {entry.Title}";
                _epgProgramToolTip.SetToolTip(box, tooltipText);
                _epgProgramToolTip.SetToolTip(text, tooltipText);
                box.MouseEnter += (_, _) => _epgProgramToolTip.Show(tooltipText, box, box.Width / 2, box.Height / 2, 6000);
                text.MouseEnter += (_, _) => _epgProgramToolTip.Show(tooltipText, text, text.Width / 2, text.Height / 2, 6000);
                box.MouseLeave += (_, _) => _epgProgramToolTip.Hide(box);
                text.MouseLeave += (_, _) => _epgProgramToolTip.Hide(text);
                box.Controls.Add(text);
                if (IsEpgEntryRecordingOrScheduled(favorite, entry, entry.StartUtc, entry.EndUtc))
                {
                    var recordingDot = CreateRecordingDot(10);
                    recordingDot.Location = new Point(Math.Max(0, width - 14), 2);
                    recordingDot.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                    box.Controls.Add(recordingDot);
                    recordingDot.BringToFront();
                }
                rowHost.Controls.Add(box);
                currentX += width;
            }

            if (currentX < axisWidth)
            {
                rowHost.Controls.Add(new Panel { Width = axisWidth - currentX, Height = rowHeight, Margin = new Padding(0) });
            }

            _epgProgramRows.Controls.Add(rowHost);
        }

        ApplyFavoriteTimelineChannelLabelWidth(channelLabelWidth);
        _epgProgramRows.Width = axisWidth;
        _epgChannelRows.Height = _epgVisibleRowCount * rowHeight;
        _epgProgramRows.Height = _epgVisibleRowCount * rowHeight;
        _epgTimelineContent.Height = _epgVisibleRowCount * rowHeight;
        _epgTimelineContent.Width = axisWidth + 20;
        ConfigureTimelineScrollBar(axisWidth, true);
        ConfigureVerticalScroll();
        _epgTimelineScroll.Invalidate();
        }
        finally
        {
            _epgTimelineContent.ResumeLayout(performLayout: false);
            _epgProgramRows.ResumeLayout(performLayout: false);
            _epgChannelRows.ResumeLayout(performLayout: false);
            _isBuildingEpgTimeline = false;
        }
    }

    private int MeasureFavoriteTimelineChannelLabelWidth(IReadOnlyList<PlaylistItem> favorites)
    {
        using var channelNameFont = new Font(Font.FontFamily, 10, FontStyle.Bold);
        var longest = 0;
        foreach (var favorite in favorites)
        {
            var imageWidth = HasFavoriteChannelImage(favorite)
                ? FavoriteChannelImageSize + (FavoriteChannelImageMargin * 2)
                : 0;
            var textWidth = TextRenderer.MeasureText(favorite.Name, channelNameFont).Width;
            var width = imageWidth
                + FavoriteTimelineChannelTextHorizontalPadding
                + textWidth
                + FavoritePlayButtonWidth
                + (FavoritePlayButtonHorizontalMargin * 2);
            longest = Math.Max(longest, width);
        }

        return Math.Max(FavoriteTimelineMinChannelLabelWidth, longest);
    }

    private void ApplyFavoriteTimelineChannelLabelWidth(int width)
    {
        _epgChannelsPanel.Width = width;
        _epgChannelRows.Width = width;
        if (_epgChannelsPanel.Parent is TableLayoutPanel epgBody && epgBody.ColumnStyles.Count > 0)
        {
            epgBody.ColumnStyles[0].SizeType = SizeType.Absolute;
            epgBody.ColumnStyles[0].Width = width;
        }
    }

    private Control CreateFavoriteChannelLabel(PlaylistItem favorite, int width)
    {
        const int rowHeight = 64;
        var labelHost = new Panel
        {
            Width = width,
            Height = rowHeight,
            Margin = new Padding(0),
            Padding = new Padding(0),
            Cursor = Cursors.Default,
            ContextMenuStrip = _favoriteTimelineContextMenu,
            Tag = favorite
        };

        var playButtonBounds = GetFavoritePlayButtonBounds(new Rectangle(0, 0, width, rowHeight));
        var playButton = new Button
        {
            Text = L("Afspil", "Play"),
            AccessibleName = L("Afspil", "Play"),
            Width = playButtonBounds.Width,
            Height = playButtonBounds.Height,
            Location = playButtonBounds.Location,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Margin = Padding.Empty,
            Cursor = Cursors.Hand,
            TabStop = false,
            Visible = false,
            UseVisualStyleBackColor = false,
            FlatStyle = FlatStyle.Flat,
            Font = CreateFavoritePlayButtonFont(),
            TextAlign = ContentAlignment.MiddleCenter,
            AutoEllipsis = false
        };
        playButton.FlatAppearance.BorderSize = 1;
        playButton.Image = GetFavoritePlayButtonImage(playButton.Size);
        if (playButton.Image is not null)
        {
            playButton.Text = string.Empty;
            playButton.ImageAlign = ContentAlignment.MiddleCenter;
            playButton.TextImageRelation = TextImageRelation.Overlay;
            playButton.Padding = Padding.Empty;
        }

        playButton.Click += async (_, _) =>
        {
            SelectFavoriteTimelineItem(favorite);
            await PlayFavoriteAsync(favorite);
        };

        var channelName = new Label
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            Padding = new Padding(6, 4, 6, 4),
            Cursor = Cursors.Default,
            ContextMenuStrip = _favoriteTimelineContextMenu,
            TextAlign = ContentAlignment.MiddleLeft,
            Text = favorite.Name,
            Font = new Font(Font.FontFamily, 10, FontStyle.Bold),
            AutoEllipsis = false
        };

        Panel? imagePanel = null;
        if (HasFavoriteChannelImage(favorite))
        {
            imagePanel = new Panel
            {
                Dock = DockStyle.Left,
                Width = FavoriteChannelImageSize + (FavoriteChannelImageMargin * 2),
                Margin = Padding.Empty,
                Cursor = Cursors.Default,
                ContextMenuStrip = _favoriteTimelineContextMenu
            };
            imagePanel.Paint += (_, e) =>
            {
                var imageBounds = new Rectangle(
                    FavoriteChannelImageMargin,
                    Math.Max(0, (imagePanel.Height - FavoriteChannelImageSize) / 2),
                    FavoriteChannelImageSize,
                    FavoriteChannelImageSize);
                DrawFavoriteChannelImage(e.Graphics, favorite, imageBounds);
            };
        }

        labelHost.Controls.Add(channelName);
        if (imagePanel is not null)
        {
            labelHost.Controls.Add(imagePanel);
        }
        labelHost.Controls.Add(playButton);
        playButton.BringToFront();
        BindFavoriteSelection(labelHost, favorite);
        BindFavoriteSelection(channelName, favorite);
        if (imagePanel is not null)
        {
            BindFavoriteSelection(imagePanel, favorite);
        }
        UpdateFavoriteChannelLabelStyle(labelHost);
        return labelHost;
    }

    private void BindFavoriteSelection(Control control, PlaylistItem favorite)
    {
        control.MouseDoubleClick += async (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                SelectFavoriteTimelineItem(favorite);
                await PlayFavoriteAsync(favorite);
            }
        };
        control.MouseDown += (_, e) =>
        {
            if (e.Button == MouseButtons.Right || e.Button == MouseButtons.Left)
            {
                SelectFavoriteTimelineItem(favorite);
            }
        };
    }

    private void SelectFavoriteTimelineItem(PlaylistItem favorite)
    {
        _selectedFavoriteTimelineItem = favorite;
        UpdateFavoriteTimelineChannelSelection();
    }

    private void UpdateFavoriteTimelineChannelSelection()
    {
        foreach (Control control in _epgChannelRows.Controls)
        {
            UpdateFavoriteChannelLabelStyle(control);
        }
    }

    private void UpdateFavoriteChannelLabelStyle(Control control)
    {
        if (control.Tag is not PlaylistItem favorite)
        {
            return;
        }

        var selected = IsSameFavoriteTimelineItem(favorite, _selectedFavoriteTimelineItem);
        var backColor = selected
            ? GetFavoriteSelectionBackColor()
            : (_darkMode ? DarkSurface : SystemColors.Control);
        var foreColor = selected ? Color.White : (_darkMode ? DarkText : SystemColors.ControlText);
        control.BackColor = backColor;
        control.ForeColor = foreColor;

        foreach (Control child in control.Controls)
        {
            if (child is Button button)
            {
                button.BackColor = GetFavoritePlayButtonBackColor();
                button.ForeColor = _darkMode ? DarkText : SystemColors.ControlText;
                button.Visible = selected;
                button.FlatAppearance.BorderColor = GetFavoritePlayButtonBorderColor();
                button.FlatAppearance.MouseOverBackColor = GetFavoritePlayButtonHoverColor();
                button.FlatAppearance.MouseDownBackColor = GetFavoritePlayButtonBackColor();
                continue;
            }

            child.BackColor = backColor;
            child.ForeColor = foreColor;
            if (child is Label label)
            {
                label.Font = IsCurrentlyPlayingChannel(favorite)
                    ? new Font(label.Font, FontStyle.Bold)
                    : new Font(label.Font, FontStyle.Regular);
            }
        }
    }

    private Color GetFavoriteSelectionBackColor() => _darkMode ? DarkFavoriteSelection : LightFavoriteSelection;

    private Color GetFavoritePlayButtonBackColor() => _darkMode ? DarkInput : SystemColors.ControlLight;

    private Color GetFavoritePlayButtonHoverColor() => DarkAccentHover;

    private Color GetFavoritePlayButtonBorderColor() => _darkMode ? DarkBorder : Color.Silver;

    private static bool IsSameFavoriteTimelineItem(PlaylistItem? left, PlaylistItem? right)
    {
        return left is not null
            && right is not null
            && left.ItemType == right.ItemType
            && left.ItemId == right.ItemId
            && string.Equals(left.Name, right.Name, StringComparison.Ordinal)
            && string.Equals(left.Url, right.Url, StringComparison.Ordinal);
    }

    private void ConfigureTimelineScrollBar(int contentWidth, bool centerOnNow)
    {
        var viewport = Math.Max(1, _epgTimelineScroll.ClientSize.Width);
        var maxOffset = Math.Max(0, contentWidth - viewport);

        var previous = Math.Max(0, Math.Min(maxOffset, _epgHorizontalScroll.Value));
        _epgHorizontalScroll.Minimum = 0;
        _epgHorizontalScroll.LargeChange = viewport;
        _epgHorizontalScroll.SmallChange = 40;
        _epgHorizontalScroll.Maximum = maxOffset + _epgHorizontalScroll.LargeChange - 1;

        if (centerOnNow)
        {
            var nowX = _epgNowLineX + (int)Math.Round((GetCurrentEpgTime() - _epgTimelineStartUtc).TotalMinutes * _epgPixelsPerMinute);
            previous = Math.Max(0, Math.Min(maxOffset, nowX - (viewport / 2)));
        }

        _epgHorizontalScroll.Value = previous;
        ApplyTimelineScroll();
        SetBackButtonAvailable(_epgBackButton, previous > 0);
        _epgForwardButton.Enabled = previous < maxOffset;
    }

    private void ApplyTimelineScroll()
    {
        var x = -_epgHorizontalScroll.Value;
        _epgTimelineContent.Left = x;
        _epgTimelineScroll.Invalidate();
    }

    private void ScrollTimelineByMinutes(int minutes)
    {
        var viewport = Math.Max(1, _epgTimelineScroll.ClientSize.Width);
        var maxOffset = Math.Max(0, _epgTimelineContent.Width - viewport);
        var step = Math.Max(20, Math.Abs(minutes) * _epgPixelsPerMinute);
        var delta = minutes < 0 ? -step : step;
        var next = Math.Max(0, Math.Min(maxOffset, _epgHorizontalScroll.Value + delta));
        if (next == _epgHorizontalScroll.Value)
        {
            return;
        }

        _epgHorizontalScroll.Value = next;
        ApplyTimelineScroll();
        SetBackButtonAvailable(_epgBackButton, next > 0);
        _epgForwardButton.Enabled = next < maxOffset;
    }

    private void ConfigureVerticalScroll()
    {
        var contentHeight = Math.Max(_epgRowHeight, _epgVisibleRowCount * _epgRowHeight);
        var viewportHeight = Math.Max(1, _epgTimelineScroll.ClientSize.Height);
        var maxOffset = Math.Max(0, contentHeight - viewportHeight);

        _epgVerticalScroll.Visible = false;
        _epgVerticalScroll.LargeChange = viewportHeight;
        _epgVerticalScroll.SmallChange = 24;
        _epgVerticalScroll.Maximum = maxOffset + _epgVerticalScroll.LargeChange - 1;
        var safeValue = Math.Max(0, Math.Min(maxOffset, _epgVerticalScroll.Value));
        _epgVerticalScroll.Value = safeValue;
        _epgSmoothScrollTarget = safeValue;
        ApplyVerticalScroll();
    }

    private void ApplyVerticalScroll()
    {
        var y = -_epgVerticalScroll.Value;
        _epgChannelRows.Top = y;
        _epgTimelineContent.Top = y;
    }

    private void ScheduleStateSave()
    {
        if (_isClosing || IsDisposed)
        {
            return;
        }

        _stateSaveDebounceTimer.Stop();
        _stateSaveDebounceTimer.Start();
    }

    private void BeginInvokeIfReady(Action action)
    {
        if (_isClosing || IsDisposed || !IsHandleCreated)
        {
            return;
        }

        try
        {
            BeginInvoke(action);
        }
        catch (ObjectDisposedException)
        {
            // Formen er lukket, og ventende UI-opdateringer skal ignoreres.
        }
        catch (InvalidOperationException)
        {
            // Formen er ved at lukke, så vent ikke på UI-opdateringer.
        }
    }

    private Task InvokeOnUiThreadAsync(Func<Task> action)
    {
        if (_isClosing || IsDisposed || !IsHandleCreated)
        {
            return Task.CompletedTask;
        }

        if (!InvokeRequired)
        {
            return action();
        }

        var completion = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            BeginInvoke(async () =>
            {
                try
                {
                    if (_isClosing || IsDisposed)
                    {
                        completion.SetResult(null);
                        return;
                    }

                    await action();
                    completion.SetResult(null);
                }
                catch (Exception ex)
                {
                    completion.SetException(ex);
                }
            });
        }
        catch (ObjectDisposedException)
        {
            completion.SetResult(null);
        }
        catch (InvalidOperationException)
        {
            completion.SetResult(null);
        }

        return completion.Task;
    }


    private void HandleFavoritesMouseWheel(object? sender, MouseEventArgs e)
    {
        var maxOffset = Math.Max(0, _epgVerticalScroll.Maximum - _epgVerticalScroll.LargeChange + 1);
        if (maxOffset <= 0)
        {
            return;
        }

        var step = Math.Max(8, _epgVerticalScroll.SmallChange / 2);
        var delta = e.Delta > 0 ? -step : step;
        _epgSmoothScrollTarget = Math.Max(0, Math.Min(maxOffset, _epgVerticalScroll.Value + delta));
        if (!_epgScrollAnimationTimer.Enabled)
        {
            _epgScrollAnimationTimer.Start();
        }
    }

    private void AnimateEpgScroll()
    {
        var current = _epgVerticalScroll.Value;
        var distance = _epgSmoothScrollTarget - current;
        if (Math.Abs(distance) <= 1)
        {
            _epgVerticalScroll.Value = _epgSmoothScrollTarget;
            ApplyVerticalScroll();
            _epgScrollAnimationTimer.Stop();
            return;
        }

        var step = Math.Sign(distance) * Math.Max(1, Math.Abs(distance) / 3);
        _epgVerticalScroll.Value = Math.Max(_epgVerticalScroll.Minimum, Math.Min(_epgVerticalScroll.Maximum - _epgVerticalScroll.LargeChange + 1, current + step));
        ApplyVerticalScroll();
    }


    private void HandleFavoritesGridMouseWheel(object? sender, MouseEventArgs e)
    {
        if (_favoritesGrid.Rows.Count == 0)
        {
            return;
        }

        if (e is HandledMouseEventArgs handled)
        {
            handled.Handled = true;
        }

        var firstDisplayed = _favoritesGrid.FirstDisplayedScrollingRowIndex;
        if (firstDisplayed < 0)
        {
            firstDisplayed = 0;
        }

        var direction = e.Delta > 0 ? -1 : 1;
        var next = Math.Max(0, Math.Min(_favoritesGrid.Rows.Count - 1, firstDisplayed + direction));
        if (next != firstDisplayed)
        {
            _favoritesGrid.FirstDisplayedScrollingRowIndex = next;
        }
    }

    private void HandleFavoritesSimpleListMouseWheel(object? sender, MouseEventArgs e)
    {
        if (_favoritesSimpleList.Items.Count == 0)
        {
            return;
        }

        if (e is HandledMouseEventArgs handled)
        {
            handled.Handled = true;
        }

        var direction = e.Delta > 0 ? -1 : 1;
        var maxTopIndex = Math.Max(0, _favoritesSimpleList.Items.Count - 1);
        var nextTopIndex = Math.Max(0, Math.Min(maxTopIndex, _favoritesSimpleList.TopIndex + direction));
        if (nextTopIndex != _favoritesSimpleList.TopIndex)
        {
            _favoritesSimpleList.TopIndex = nextTopIndex;
        }
    }

    private void FavoritesSimpleListDrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _favoritesSimpleList.Items.Count)
        {
            return;
        }

        var selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        var backColor = selected
            ? GetFavoriteSelectionBackColor()
            : (_darkMode ? DarkSurface : SystemColors.Control);
        using (var backBrush = new SolidBrush(backColor))
        {
            e.Graphics.FillRectangle(backBrush, e.Bounds);
        }

        var foreColor = selected ? Color.White : (_darkMode ? DarkText : SystemColors.ControlText);
        var item = _favoritesSimpleList.Items[e.Index] as PlaylistItem;
        if (_compactFavoritesView)
        {
            using var compactFont = item is not null && IsCurrentlyPlayingFavorite(item)
                ? new Font(e.Font ?? _favoritesSimpleList.Font, FontStyle.Bold)
                : null;
            TextRenderer.DrawText(
                e.Graphics,
                item?.Name ?? _favoritesSimpleList.Items[e.Index]?.ToString() ?? string.Empty,
                compactFont ?? e.Font ?? _favoritesSimpleList.Font,
                e.Bounds,
                foreColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            e.DrawFocusRectangle();
            return;
        }

        var showActionButtons = ShouldShowFavoritesSimpleActionButtons(selected, item);
        var actionButtonWidth = showActionButtons ? GetFavoritesSimpleSelectedButtonsWidth(item) : 0;
        var textBounds = showActionButtons
            ? new Rectangle(
                e.Bounds.Left,
                e.Bounds.Top,
                Math.Max(0, e.Bounds.Width - actionButtonWidth),
                e.Bounds.Height)
            : e.Bounds;
        if (item is not null && HasFavoriteChannelImage(item))
        {
            var imageBounds = new Rectangle(
                textBounds.Left + FavoriteChannelImageMargin,
                textBounds.Top + Math.Max(0, (textBounds.Height - FavoriteChannelImageSize) / 2),
                FavoriteChannelImageSize,
                FavoriteChannelImageSize);
            DrawFavoriteChannelImage(e.Graphics, item, imageBounds);
            var offset = FavoriteChannelImageSize + (FavoriteChannelImageMargin * 2);
            textBounds = new Rectangle(textBounds.Left + offset, textBounds.Top, Math.Max(0, textBounds.Width - offset), textBounds.Height);
        }

        var isCurrentlyPlaying = IsCurrentlyPlayingFavorite(item);
        var showWatchedIndicator = item is not null && IsWatchedEpisode(item);
        var emphasizeProgress = item is not null && (showWatchedIndicator || HasPartialEpisodeProgress(item) || isCurrentlyPlaying);
        if (showWatchedIndicator)
        {
            const int eyeWidth = 28;
            var eyeBounds = new Rectangle(Math.Max(textBounds.Left, textBounds.Right - eyeWidth), textBounds.Top, eyeWidth, textBounds.Height);
            TextRenderer.DrawText(
                e.Graphics,
                "👁",
                e.Font ?? _favoritesSimpleList.Font,
                eyeBounds,
                Color.Gold,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            textBounds = new Rectangle(textBounds.Left, textBounds.Top, Math.Max(0, textBounds.Width - eyeWidth), textBounds.Height);
        }

        var itemFont = GetFavoritesSimpleItemFont(e.Font ?? _favoritesSimpleList.Font, emphasizeProgress);
        try
        {
            if (item is null)
            {
                TextRenderer.DrawText(
                    e.Graphics,
                    _favoritesSimpleList.Items[e.Index]?.ToString() ?? string.Empty,
                    itemFont,
                    textBounds,
                    foreColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
            else
            {
                DrawFavoriteListText(e.Graphics, item, itemFont, textBounds, foreColor);
            }
        }
        finally
        {
            if (!ReferenceEquals(itemFont, e.Font) && !ReferenceEquals(itemFont, _favoritesSimpleList.Font))
            {
                itemFont.Dispose();
            }
        }

        if (showActionButtons)
        {
            DrawFavoritesSimpleActionButtons(e.Graphics, e.Bounds, item);
        }

        if (_favoritesSimpleDragInsertIndex == e.Index || (_favoritesSimpleDragInsertIndex == _favoritesSimpleList.Items.Count && e.Index == _favoritesSimpleList.Items.Count - 1))
        {
            var y = _favoritesSimpleDragInsertIndex == e.Index ? e.Bounds.Top : e.Bounds.Bottom;
            using var pen = new Pen(_darkMode ? DarkText : SystemColors.Highlight, 2);
            e.Graphics.DrawLine(pen, e.Bounds.Left, y, e.Bounds.Right, y);
        }
    }


    private void DrawFavoriteListText(Graphics graphics, PlaylistItem? item, Font baseFont, Rectangle bounds, Color foreColor)
    {
        if (item is null || bounds.Width <= 0)
        {
            return;
        }

        var nameFont = baseFont;
        var nameSize = TextRenderer.MeasureText(item.Name, nameFont);
        var nameWidth = Math.Min(nameSize.Width, bounds.Width);
        var nameBounds = new Rectangle(bounds.Left, bounds.Top, nameWidth, bounds.Height);
        TextRenderer.DrawText(
            graphics,
            item.Name,
            nameFont,
            nameBounds,
            foreColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

        var programInfo = GetCachedFavoriteProgramInfo(item);
        if (programInfo.IsEmpty)
        {
            return;
        }

        var programX = bounds.Left + nameWidth;
        if (programX >= bounds.Right)
        {
            return;
        }

        using var labelFont = new Font(nameFont.FontFamily, nameFont.Size * 0.8f, FontStyle.Bold);
        using var programFont = new Font(nameFont.FontFamily, nameFont.Size * 0.8f, nameFont.Style | FontStyle.Italic);
        var lineHeight = Math.Max(labelFont.Height, programFont.Height);
        var totalHeight = lineHeight * 2;
        var top = bounds.Top + Math.Max(0, (bounds.Height - totalHeight) / 2);
        var programBounds = new Rectangle(programX, top, bounds.Right - programX, lineHeight);
        DrawFavoriteProgramLine(graphics, programBounds, "Nu:", programInfo.CurrentTitle, labelFont, programFont);
        programBounds.Y += lineHeight;
        DrawFavoriteProgramLine(graphics, programBounds, "Næste:", programInfo.NextTitle, labelFont, programFont);
    }

    private static void DrawFavoriteProgramLine(Graphics graphics, Rectangle bounds, string label, string title, Font labelFont, Font programFont)
    {
        if (bounds.Width <= 0 || string.IsNullOrWhiteSpace(title))
        {
            return;
        }

        var labelText = $" {label} ";
        var labelWidth = Math.Min(TextRenderer.MeasureText(labelText, labelFont).Width, bounds.Width);
        var labelBounds = new Rectangle(bounds.Left, bounds.Top, labelWidth, bounds.Height);
        TextRenderer.DrawText(
            graphics,
            labelText,
            labelFont,
            labelBounds,
            Color.White,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

        var titleBounds = new Rectangle(bounds.Left + labelWidth, bounds.Top, Math.Max(0, bounds.Width - labelWidth), bounds.Height);
        TextRenderer.DrawText(
            graphics,
            title,
            programFont,
            titleBounds,
            Color.LightGray,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    private FavoriteProgramInfo GetCachedFavoriteProgramInfo(PlaylistItem item)
    {
        if (_compactFavoritesView || !_showCurrentProgramInFavorites || !_favoritesSimpleHost.Visible)
        {
            return FavoriteProgramInfo.Empty;
        }

        var key = GetFavoriteProgramCacheKey(item);
        if (_favoriteCurrentProgramTitleCache.TryGetValue(key, out var cachedInfo))
        {
            return cachedInfo;
        }

        var programInfo = GetFavoriteProgramInfo(item);
        _favoriteCurrentProgramTitleCache[key] = programInfo;
        return programInfo;
    }

    private void RefreshCurrentProgramFavoriteTextRows()
    {
        if (_compactFavoritesView || !_showCurrentProgramInFavorites || !_favoritesSimpleHost.Visible)
        {
            return;
        }

        for (var i = 0; i < _favoritesSimpleList.Items.Count; i++)
        {
            if (_favoritesSimpleList.Items[i] is not PlaylistItem item)
            {
                continue;
            }

            var key = GetFavoriteProgramCacheKey(item);
            var programInfo = GetFavoriteProgramInfo(item);
            if (_favoriteCurrentProgramTitleCache.TryGetValue(key, out var cachedInfo)
                && cachedInfo == programInfo)
            {
                continue;
            }

            _favoriteCurrentProgramTitleCache[key] = programInfo;
            InvalidateListWidthCache(_favoritesSimpleList);
            UpdateListHorizontalExtent(_favoritesSimpleList);
            _favoritesSimpleList.Invalidate(_favoritesSimpleList.GetItemRectangle(i));
        }
    }

    private static string GetFavoriteProgramCacheKey(PlaylistItem item)
    {
        return $"{item.ItemType}:{item.ItemId}:{item.Url}:{item.Name}";
    }

    private FavoriteProgramInfo GetFavoriteProgramInfo(PlaylistItem item)
    {
        var channelId = ResolveEpgChannelId(item);
        if (string.IsNullOrWhiteSpace(channelId)
            || !_epgEntriesByChannel.TryGetValue(channelId, out var entries)
            || entries.Count == 0)
        {
            return FavoriteProgramInfo.Empty;
        }

        var now = GetCurrentEpgTime();
        var currentEntry = entries.FirstOrDefault(entry => GetEpgDisplayTime(entry.StartUtc) <= now && GetEpgDisplayTime(entry.EndUtc) > now);
        var currentEntryEnd = currentEntry is null ? (DateTime?)null : GetEpgDisplayTime(currentEntry.EndUtc);
        var nextEntry = entries
            .Where(entry => GetEpgDisplayTime(entry.StartUtc) > now && (currentEntryEnd is null || GetEpgDisplayTime(entry.StartUtc) >= currentEntryEnd.Value))
            .OrderBy(entry => GetEpgDisplayTime(entry.StartUtc))
            .FirstOrDefault();

        return new FavoriteProgramInfo(
            currentEntry?.Title?.Trim() ?? string.Empty,
            nextEntry?.Title?.Trim() ?? string.Empty);
    }

    private static int GetFavoriteActionButtonHeight(Rectangle itemBounds)
    {
        return Math.Min(32, Math.Max(20, itemBounds.Height - 6));
    }

    private Rectangle GetFavoritePlayButtonBounds(Rectangle itemBounds)
    {
        var buttonHeight = GetFavoriteActionButtonHeight(itemBounds);
        return new Rectangle(
            itemBounds.Right - FavoritePlayButtonWidth - FavoritePlayButtonHorizontalMargin,
            itemBounds.Top + Math.Max(2, (itemBounds.Height - buttonHeight) / 2),
            FavoritePlayButtonWidth,
            buttonHeight);
    }

    private Rectangle GetFavoriteNowPlayingButtonBounds(Rectangle itemBounds)
    {
        var buttonHeight = GetFavoriteActionButtonHeight(itemBounds);
        return new Rectangle(
            itemBounds.Right - FavoriteNowPlayingButtonWidth - FavoritePlayButtonHorizontalMargin,
            itemBounds.Top + Math.Max(2, (itemBounds.Height - buttonHeight) / 2),
            FavoriteNowPlayingButtonWidth,
            buttonHeight);
    }

    private Font CreateFavoritePlayButtonFont()
    {
        return new Font(_favoritesSimpleList.Font.FontFamily, _favoritesSimpleList.Font.Size * 0.9f, _favoritesSimpleList.Font.Style);
    }

    private static void DrawCenteredImage(Graphics graphics, Image image, Rectangle bounds, int verticalOffset = 0)
    {
        var sourceBounds = GetVisibleImageBounds(image);
        var x = bounds.Left + Math.Max(0, (bounds.Width - sourceBounds.Width) / 2);
        var y = bounds.Top + Math.Max(0, (bounds.Height - sourceBounds.Height) / 2) + verticalOffset;
        graphics.DrawImage(image, new Rectangle(x, y, sourceBounds.Width, sourceBounds.Height), sourceBounds, GraphicsUnit.Pixel);
    }

    private Image GetFavoritePlayButtonImage(Size targetSize)
    {
        var cacheKey = $"favorite-play:{targetSize.Width}x{targetSize.Height}";
        if (_buttonImages.TryGetValue(cacheKey, out var cachedImage))
        {
            return cachedImage;
        }

        var image = new Bitmap(Math.Max(1, targetSize.Width), Math.Max(1, targetSize.Height));
        using var graphics = Graphics.FromImage(image);
        graphics.Clear(Color.Transparent);
        DrawFavoritePlayIcon(graphics, new Rectangle(Point.Empty, targetSize));
        _buttonImages[cacheKey] = image;
        return image;
    }

    private static void DrawFavoritePlayIcon(Graphics graphics, Rectangle bounds)
    {
        var previousSmoothingMode = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        try
        {
            var iconHeight = Math.Max(8f, Math.Min(18f, bounds.Height * 0.46f));
            var iconWidth = iconHeight * 0.88f;
            var centerX = bounds.Left + (bounds.Width / 2f);
            var centerY = bounds.Top + (bounds.Height / 2f);
            var left = centerX - (iconWidth / 3f);
            var right = left + iconWidth;
            var top = centerY - (iconHeight / 2f);
            var bottom = centerY + (iconHeight / 2f);

            using var path = new GraphicsPath();
            path.AddPolygon(
            [
                new PointF(left, top),
                new PointF(left, bottom),
                new PointF(right, centerY)
            ]);
            using var brush = new SolidBrush(Color.White);
            graphics.FillPath(brush, path);
        }
        finally
        {
            graphics.SmoothingMode = previousSmoothingMode;
        }
    }

    private void DrawFavoritePlayButton(Graphics graphics, Rectangle bounds)
    {
        var fill = GetFavoritePlayButtonBackColor();
        var border = GetFavoritePlayButtonBorderColor();

        using var fillBrush = new SolidBrush(fill);
        using var borderPen = new Pen(border);
        graphics.FillRectangle(fillBrush, bounds);
        graphics.DrawRectangle(borderPen, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
        DrawFavoritePlayIcon(graphics, bounds);
    }

    private enum FavoriteEpisodeAction
    {
        None,
        Play,
        Resume,
        Restart
    }

    private bool HasPartialEpisodeProgress(PlaylistItem item)
    {
        return item.ItemType is PlaylistItemType.Series or PlaylistItemType.Movie
            && !IsWatchedEpisode(item)
            && _episodePlaybackPositions.TryGetValue(GetEpisodeWatchKey(item), out var position)
            && position > 0;
    }

    private bool CanShowResumeRestartButtons(PlaylistItem item)
    {
        return (ActiveFavoritesTab == "Serier" && _favoriteSeriesNavigationLevel == 2 && item.ItemType == PlaylistItemType.Series)
            || (ActiveFavoritesTab == "Film" && item.ItemType == PlaylistItemType.Movie);
    }

    private bool ShouldShowFavoritesSimpleActionButtons(bool selected, PlaylistItem? item)
    {
        if (_compactFavoritesView)
        {
            return false;
        }

        return IsFavoriteSeriesEpisodeRow(item)
            || (!_simpleMode && (selected || IsCurrentlyPlayingFavorite(item)));
    }

    private bool IsFavoriteSeriesEpisodeRow(PlaylistItem? item)
    {
        return ActiveFavoritesTab == "Serier"
            && _favoriteSeriesNavigationLevel == 2
            && item?.ItemType == PlaylistItemType.Series;
    }

    private int GetFavoritesSimpleSelectedButtonsWidth(object? item)
    {
        if (item is PlaylistItem currentItem && IsCurrentlyPlayingFavorite(currentItem))
        {
            return FavoriteNowPlayingButtonWidth + (FavoritePlayButtonHorizontalMargin * 2);
        }

        if (item is PlaylistItem playlistItem && HasPartialEpisodeProgress(playlistItem) && CanShowResumeRestartButtons(playlistItem))
        {
            return FavoritePlayButtonWidth + FavoriteRestartButtonWidth + (FavoritePlayButtonHorizontalMargin * 3);
        }

        return ShouldShowFavoritesSimplePlayButton(item)
            ? FavoritePlayButtonWidth + (FavoritePlayButtonHorizontalMargin * 2)
            : 0;
    }

    private Rectangle GetFavoriteActionButtonBounds(Rectangle itemBounds, int buttonIndexFromRight)
    {
        var buttonHeight = GetFavoriteActionButtonHeight(itemBounds);
        var buttonWidth = buttonIndexFromRight == 1 ? FavoriteRestartButtonWidth : FavoritePlayButtonWidth;
        var right = itemBounds.Right - FavoritePlayButtonHorizontalMargin;
        if (buttonIndexFromRight > 0)
        {
            right -= FavoritePlayButtonWidth + FavoritePlayButtonHorizontalMargin;
        }

        return new Rectangle(
            right - buttonWidth,
            itemBounds.Top + Math.Max(2, (itemBounds.Height - buttonHeight) / 2),
            buttonWidth,
            buttonHeight);
    }

    private void DrawFavoritesSimpleActionButtons(Graphics graphics, Rectangle bounds, PlaylistItem? item)
    {
        if (item is null)
        {
            return;
        }

        if (IsCurrentlyPlayingFavorite(item))
        {
            DrawFavoriteActionButton(graphics, GetFavoriteNowPlayingButtonBounds(bounds), "Afspiller", isNowPlaying: true);
            return;
        }

        if (HasPartialEpisodeProgress(item) && CanShowResumeRestartButtons(item))
        {
            DrawFavoriteActionButton(graphics, GetFavoriteActionButtonBounds(bounds, 1), "Start forfra");
            DrawFavoriteActionButton(graphics, GetFavoriteActionButtonBounds(bounds, 0), "Fortsæt");
            return;
        }

        if (ShouldShowFavoritesSimplePlayButton(item))
        {
            DrawFavoriteActionButton(graphics, GetFavoritePlayButtonBounds(bounds), PlayIconText, isHovered: _favoritesSimplePlayButtonHoverIndex == _favoritesSimpleList.SelectedIndex);
        }
    }

    private void DrawFavoriteActionButton(Graphics graphics, Rectangle bounds, string text, bool isNowPlaying = false, bool isHovered = false)
    {
        var isPlayButton = string.Equals(text, PlayIconText, StringComparison.Ordinal);
        using var backBrush = new SolidBrush(isNowPlaying
            ? GetFavoritePlayButtonBackColor()
            : isPlayButton && isHovered ? GetFavoritePlayButtonHoverColor()
            : isPlayButton ? GetFavoritePlayButtonBackColor() : (_darkMode ? DarkFavoriteAccent : LightFavoriteAccent));
        using var borderPen = new Pen(isNowPlaying
            ? GetFavoritePlayButtonBorderColor()
            : isPlayButton ? GetFavoritePlayButtonBorderColor() : (_darkMode ? DarkBorder : Color.Silver));
        graphics.FillRectangle(backBrush, bounds);
        graphics.DrawRectangle(borderPen, bounds);
        if (isPlayButton)
        {
            DrawFavoritePlayIcon(graphics, bounds);
            return;
        }

        var textColor = (isNowPlaying || isPlayButton)
            ? (_darkMode ? DarkText : SystemColors.ControlText)
            : Color.White;
        using var playButtonFont = CreateFavoritePlayButtonFont();
        TextRenderer.DrawText(
            graphics,
            text,
            playButtonFont,
            bounds,
            textColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
    }

    private FavoriteEpisodeAction GetFavoriteEpisodeActionAt(Point location, int index)
    {
        if (_compactFavoritesView)
        {
            return FavoriteEpisodeAction.None;
        }

        if (index < 0 || index >= _favoritesSimpleList.Items.Count)
        {
            return FavoriteEpisodeAction.None;
        }

        if (_favoritesSimpleList.Items[index] is not PlaylistItem item)
        {
            return FavoriteEpisodeAction.None;
        }

        if (_simpleMode && !IsFavoriteSeriesEpisodeRow(item))
        {
            return FavoriteEpisodeAction.None;
        }

        if (index != _favoritesSimpleList.SelectedIndex && !IsFavoriteSeriesEpisodeRow(item))
        {
            return FavoriteEpisodeAction.None;
        }

        if (IsCurrentlyPlayingFavorite(item))
        {
            return FavoriteEpisodeAction.None;
        }

        var bounds = _favoritesSimpleList.GetItemRectangle(index);
        if (HasPartialEpisodeProgress(item) && CanShowResumeRestartButtons(item))
        {
            if (GetFavoriteActionButtonBounds(bounds, 0).Contains(location))
            {
                return FavoriteEpisodeAction.Resume;
            }

            if (GetFavoriteActionButtonBounds(bounds, 1).Contains(location))
            {
                return FavoriteEpisodeAction.Restart;
            }

            return FavoriteEpisodeAction.None;
        }

        return ShouldShowFavoritesSimplePlayButton(item) && GetFavoritePlayButtonBounds(bounds).Contains(location)
            ? FavoriteEpisodeAction.Play
            : FavoriteEpisodeAction.None;
    }

    private static string GetEpisodeWatchKey(PlaylistItem item)
    {
        var itemPart = item.ItemId > 0
            ? item.ItemId.ToString(CultureInfo.InvariantCulture)
            : !string.IsNullOrWhiteSpace(item.Url) ? item.Url.Trim() : item.Name.Trim();
        return $"{item.SourceKey ?? string.Empty}|{itemPart}";
    }

    private bool IsWatchedEpisode(PlaylistItem item)
    {
        return item.ItemType is PlaylistItemType.Series or PlaylistItemType.Movie && _watchedEpisodeKeys.Contains(GetEpisodeWatchKey(item));
    }

    private bool IsCurrentlyPlayingChannel(PlaylistItem? item)
    {
        return item is not null
            && item.ItemType is PlaylistItemType.Live or PlaylistItemType.Favorite
            && _currentPlayingItem is not null
            && IsSamePlaylistItem(item, _currentPlayingItem);
    }

    private bool IsCurrentlyPlayingFavorite(PlaylistItem? item)
    {
        return item is not null
            && _currentPlaybackFromFavorites
            && _currentPlayingItem is not null
            && IsSamePlaylistItem(item, _currentPlayingItem);
    }

    private bool TryAutoPlayNextFavoriteEpisode()
    {
        if (!_autoPlayNextEpisode || !_currentPlaybackFromFavorites || _currentPlayingItem?.ItemType != PlaylistItemType.Series)
        {
            return false;
        }

        var episodes = GetOrderedFavoriteSeriesEpisodes();
        var index = episodes.FindIndex(item => IsSamePlaylistItem(item, _currentPlayingItem));
        if (index < 0 || index + 1 >= episodes.Count)
        {
            return false;
        }

        var nextEpisode = CreateFavoriteFromSelection(episodes[index + 1]);
        SelectFavoriteSeriesEpisodeInList(nextEpisode);
        _ = PlayFavoriteAsync(nextEpisode);
        return true;
    }

    private void SelectFavoriteSeriesEpisodeInList(PlaylistItem episode)
    {
        foreach (var pair in _favoriteSeriesEpisodesBySeason
            .OrderBy(pair => GetSeasonSortKey(pair.Key))
            .ThenBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase))
        {
            if (!pair.Value.Any(item => IsSamePlaylistItem(item, episode)))
            {
                continue;
            }

            _favoriteSeriesNavigationLevel = 2;
            _activeFavoriteSeriesSeason = pair.Key;
            RefreshFavoriteSeriesNavigationList();
            for (var i = 0; i < _favoritesSimpleList.Items.Count; i++)
            {
                if (_favoritesSimpleList.Items[i] is PlaylistItem listEpisode && IsSamePlaylistItem(listEpisode, episode))
                {
                    _favoritesSimpleList.SelectedIndex = i;
                    _favoritesSimpleList.TopIndex = Math.Max(0, i - 2);
                    break;
                }
            }
            return;
        }
    }

    private List<PlaylistItem> GetOrderedFavoriteSeriesEpisodes()
    {
        return _favoriteSeriesEpisodesBySeason
            .OrderBy(pair => GetSeasonSortKey(pair.Key))
            .ThenBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .SelectMany(pair => pair.Value
                .OrderBy(GetEpisodeSortKey)
                .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase))
            .ToList();
    }

    private static int GetSeasonSortKey(string seasonKey)
    {
        var match = Regex.Match(seasonKey.Trim(), @"^S0*(\d+)$", RegexOptions.IgnoreCase);
        return match.Success && int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seasonNumber)
            ? seasonNumber
            : int.MaxValue;
    }

    private static int GetEpisodeSortKey(PlaylistItem item)
    {
        var name = item.OriginalName ?? item.Name;
        var match = Regex.Match(name, @"S\d{1,2}E0*(\d+)", RegexOptions.IgnoreCase);
        if (!match.Success)
        {
            match = Regex.Match(name, @"\bE0*(\d+)\b", RegexOptions.IgnoreCase);
        }

        if (match.Success && int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var episodeNumber))
        {
            return episodeNumber;
        }

        return item.ItemId > 0 ? item.ItemId : int.MaxValue;
    }


    private void MarkCurrentEpisodeWatched()
    {
        if (!_currentPlaybackFromFavorites || _currentPlayingItem?.ItemType is not (PlaylistItemType.Series or PlaylistItemType.Movie) || string.IsNullOrWhiteSpace(_currentPlayingItem.Url))
        {
            return;
        }

        var key = GetEpisodeWatchKey(_currentPlayingItem);
        _watchedEpisodeKeys.Add(key);
        _episodePlaybackPositions.Remove(key);
        SaveState();
        _favoritesSimpleList.Invalidate();
    }

    private void TrackCurrentEpisodeProgress(long time, long length)
    {
        if (!_currentPlaybackFromFavorites || _currentPlayingItem?.ItemType is not (PlaylistItemType.Series or PlaylistItemType.Movie) || string.IsNullOrWhiteSpace(_currentPlayingItem.Url) || length <= 0 || time <= 0)
        {
            return;
        }

        var key = GetEpisodeWatchKey(_currentPlayingItem);
        var hadProgress = _episodePlaybackPositions.ContainsKey(key);
        _episodePlaybackPositions[key] = time;

        var ratio = (double)time / length;
        var changedWatchedState = ratio >= 0.90 && _watchedEpisodeKeys.Add(key);
        if (!hadProgress || changedWatchedState)
        {
            _favoritesSimpleList.Invalidate();
        }

        if (changedWatchedState || !hadProgress || (DateTime.UtcNow - _lastEpisodeProgressSaveUtc).TotalSeconds >= 5)
        {
            _lastEpisodeProgressSaveUtc = DateTime.UtcNow;
            SaveState();
        }
    }

    private async Task PlayFavoriteEpisodeAsync(PlaylistItem episode, bool resume)
    {
        var resumePosition = resume && _episodePlaybackPositions.TryGetValue(GetEpisodeWatchKey(episode), out var position)
            ? position
            : 0;
        if (!resume)
        {
            _episodePlaybackPositions.Remove(GetEpisodeWatchKey(episode));
            SaveState();
        }

        if (resumePosition > 0)
        {
            _pendingResumeItem = episode;
            _pendingResumePositionMs = resumePosition;
        }

        await PlayFavoriteAsync(episode);
    }

    private void ApplyPendingResumePosition(long length)
    {
        if (_pendingResumeItem is null || _pendingResumePositionMs <= 0 || _currentPlayingItem is null || length <= _pendingResumePositionMs)
        {
            return;
        }

        if (!IsSamePlaylistItem(_currentPlayingItem, _pendingResumeItem))
        {
            _pendingResumeItem = null;
            _pendingResumePositionMs = 0;
            return;
        }

        _mediaPlayer.Time = _pendingResumePositionMs;
        _pendingResumeItem = null;
        _pendingResumePositionMs = 0;
    }

    private void ResetWatchedEpisodes()
    {
        if (_watchedEpisodeKeys.Count == 0 && _episodePlaybackPositions.Count == 0)
        {
            ShowTemporaryStatus("Der er ingen sete titler at nulstille.", 5000);
            return;
        }

        _watchedEpisodeKeys.Clear();
        _episodePlaybackPositions.Clear();
        SaveState();
        _favoritesSimpleList.Invalidate();
        ShowTemporaryStatus("Sete titler er nulstillet.", 5000);
    }

    private bool ShouldShowFavoritesSimplePlayButton(object? item)
    {
        if (_compactFavoritesView)
        {
            return false;
        }

        if (item is not PlaylistItem playlistItem)
        {
            return false;
        }

        if (IsFavoriteSeriesEpisodeRow(playlistItem))
        {
            return true;
        }

        return !_simpleMode && (ActiveFavoritesTab != "Serier" || _favoriteSeriesNavigationLevel >= 2);
    }

    private Font GetFavoritesSimpleItemFont(Font baseFont, bool watchedEpisode = false)
    {
        var style = watchedEpisode ? baseFont.Style | FontStyle.Bold : baseFont.Style;
        return ActiveFavoritesTab == "Serier" && _favoriteSeriesNavigationLevel == 2
            ? new Font(baseFont.FontFamily, baseFont.Size * 0.8f, style)
            : watchedEpisode ? new Font(baseFont.FontFamily, baseFont.Size, style) : baseFont;
    }

    private bool IsFavoritePlayButtonHit(Point location, int index)
    {
        if (index < 0 || index >= _favoritesSimpleList.Items.Count || index != _favoritesSimpleList.SelectedIndex)
        {
            return false;
        }

        return GetFavoriteEpisodeActionAt(location, index) != FavoriteEpisodeAction.None;
    }

    private async void FavoritesSimpleListMouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        var index = _favoritesSimpleList.IndexFromPoint(e.Location);
        if (index < 0)
        {
            _favoritesSimpleList.ClearSelected();
            _favoritesSimpleDragIndex = -1;
            _favoritesSimpleList.Invalidate();
            return;
        }

        var action = GetFavoriteEpisodeActionAt(e.Location, index);
        if (action != FavoriteEpisodeAction.None && _favoritesSimpleList.Items[index] is PlaylistItem favorite)
        {
            _favoritesSimpleDragIndex = -1;
            if (action == FavoriteEpisodeAction.Resume)
            {
                await PlayFavoriteEpisodeAsync(favorite, resume: true);
            }
            else if (action == FavoriteEpisodeAction.Restart)
            {
                await PlayFavoriteEpisodeAsync(favorite, resume: false);
            }
            else
            {
                await PlayFavoriteAsync(favorite);
            }
            return;
        }

        if (e.Clicks > 1)
        {
            _favoritesSimpleDragIndex = -1;
            return;
        }

        _favoritesSimpleDragIndex = index;
        _favoritesSimpleDragStartPoint = e.Location;
    }

    private void FavoritesSimpleListMouseMove(object? sender, MouseEventArgs e)
    {
        UpdateFavoritePlayButtonHover(e.Location);
        HidePlaylistItemTooltip(_favoritesSimpleList);

        if (e.Button != MouseButtons.Left || _favoritesSimpleDragIndex < 0 || _favoritesSimpleDragIndex >= _favoritesSimpleList.Items.Count)
        {
            return;
        }

        if (IsWithinDragThreshold(_favoritesSimpleDragStartPoint, e.Location))
        {
            return;
        }

        if (_favoritesSimpleList.Items[_favoritesSimpleDragIndex] is PlaylistItem item)
        {
            _favoritesSimpleList.DoDragDrop(item, DragDropEffects.Move);
        }
    }

    private void FavoritesSimpleListMouseLeave(object? sender, EventArgs e)
    {
        var previousHoverIndex = _favoritesSimplePlayButtonHoverIndex;
        _favoritesSimplePlayButtonHoverIndex = -1;
        if (previousHoverIndex >= 0 && previousHoverIndex < _favoritesSimpleList.Items.Count)
        {
            _favoritesSimpleList.Invalidate(_favoritesSimpleList.GetItemRectangle(previousHoverIndex));
        }
        _favoritesSimpleList.Cursor = Cursors.Default;
        HidePlaylistItemTooltip(_favoritesSimpleList);
    }

    private void UpdateFavoritePlayButtonHover(Point location)
    {
        var index = _favoritesSimpleList.IndexFromPoint(location);
        var hoverIndex = IsFavoritePlayButtonHit(location, index) ? index : -1;
        if (_favoritesSimplePlayButtonHoverIndex == hoverIndex)
        {
            return;
        }

        var previousHoverIndex = _favoritesSimplePlayButtonHoverIndex;
        _favoritesSimplePlayButtonHoverIndex = hoverIndex;
        _favoritesSimpleList.Cursor = hoverIndex >= 0 ? Cursors.Hand : Cursors.Default;
        if (previousHoverIndex >= 0 && previousHoverIndex < _favoritesSimpleList.Items.Count)
        {
            _favoritesSimpleList.Invalidate(_favoritesSimpleList.GetItemRectangle(previousHoverIndex));
        }
        if (hoverIndex >= 0 && hoverIndex < _favoritesSimpleList.Items.Count)
        {
            _favoritesSimpleList.Invalidate(_favoritesSimpleList.GetItemRectangle(hoverIndex));
        }
    }

    private void FavoritesSimpleListDragOver(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetDataPresent(typeof(PlaylistItem)) != true)
        {
            e.Effect = DragDropEffects.None;
            ClearFavoritesSimpleDropIndicator();
            return;
        }

        e.Effect = DragDropEffects.Move;
        var clientPoint = _favoritesSimpleList.PointToClient(new Point(e.X, e.Y));
        var insertIndex = GetFavoritesSimpleInsertionIndex(clientPoint);
        if (_favoritesSimpleDragInsertIndex != insertIndex)
        {
            _favoritesSimpleDragInsertIndex = insertIndex;
            _favoritesSimpleList.Invalidate();
        }
    }

    private void FavoritesSimpleListDragDrop(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetData(typeof(PlaylistItem)) is not PlaylistItem item)
        {
            ClearFavoritesSimpleDropIndicator();
            return;
        }

        var sourceIndex = FindFavoriteIndex(item);
        if (sourceIndex < 0)
        {
            ClearFavoritesSimpleDropIndicator();
            return;
        }

        var scopedFavorites = GetScopedFavorites().ToList();
        var targetIndex = GetFavoriteGlobalInsertionIndex(scopedFavorites, _favoritesSimpleDragInsertIndex < 0 ? scopedFavorites.Count : _favoritesSimpleDragInsertIndex);
        ClearFavoritesSimpleDropIndicator();
        MoveFavoriteToIndex(sourceIndex, targetIndex);
        _favoritesSimpleDragIndex = -1;
    }

    private int GetFavoritesSimpleInsertionIndex(Point clientPoint)
    {
        var count = _favoritesSimpleList.Items.Count;
        if (count == 0)
        {
            return 0;
        }

        var itemIndex = _favoritesSimpleList.IndexFromPoint(clientPoint);
        if (itemIndex < 0)
        {
            return clientPoint.Y < 0 ? 0 : count;
        }

        var itemBounds = _favoritesSimpleList.GetItemRectangle(itemIndex);
        return clientPoint.Y < itemBounds.Top + (itemBounds.Height / 2)
            ? itemIndex
            : itemIndex + 1;
    }

    private void FavoritesSimpleListPaintDropIndicator(object? sender, PaintEventArgs e)
    {
        if (_favoritesSimpleDragInsertIndex < 0)
        {
            return;
        }

        var y = 0;
        if (_favoritesSimpleList.Items.Count > 0)
        {
            if (_favoritesSimpleDragInsertIndex >= _favoritesSimpleList.Items.Count)
            {
                var lastItem = _favoritesSimpleList.GetItemRectangle(_favoritesSimpleList.Items.Count - 1);
                y = lastItem.Bottom;
            }
            else
            {
                y = _favoritesSimpleList.GetItemRectangle(_favoritesSimpleDragInsertIndex).Top;
            }
        }

        using var pen = new Pen(_darkMode ? DarkText : SystemColors.Highlight, 2);
        e.Graphics.DrawLine(pen, 0, y, _favoritesSimpleList.ClientSize.Width, y);
    }

    private void ClearFavoritesSimpleDropIndicator()
    {
        if (_favoritesSimpleDragInsertIndex < 0)
        {
            return;
        }

        _favoritesSimpleDragInsertIndex = -1;
        _favoritesSimpleList.Invalidate();
    }

    private async Task DownloadSelectedAsync()
    {
        var selected = GetSelectedItem();
        if (selected is null)
        {
            return;
        }

        var profile = FindProfileForItem(selected);
        if (profile is null && selected.ItemType == PlaylistItemType.Series && string.IsNullOrWhiteSpace(selected.Url))
        {
            ShowAppMessage("Vælg en streamingtjeneste først.");
            return;
        }

        PlaylistItem? target = selected;
        if (selected.ItemType == PlaylistItemType.Live)
        {
            ShowAppMessage("Download understøttes kun for film og serier.");
            return;
        }

        if (selected.ItemType == PlaylistItemType.Series && string.IsNullOrWhiteSpace(selected.Url))
        {
            var episodes = await XtreamClient.ResolveSeriesEpisodesAsync(profile!.ServerUrl, profile.Username, profile.Password, selected);
            if (episodes.Count == 0)
            {
                ShowAppMessage("Kunne ikke finde episode til serien.");
                return;
            }

            target = SelectSeriesEpisode(episodes, "Vælg episode", "Download", true);
            if (target is null)
            {
                return;
            }
        }

        await DownloadItemAsync(target);
    }

    private async Task DownloadSelectedSeriesGroupAsync()
    {
        var episodes = await ResolveSelectedSeriesEpisodesForBulkDownloadAsync();
        if (episodes.Count == 0)
        {
            ShowAppMessage("Der blev ikke fundet episoder til download.");
            return;
        }

        var confirm = ShowConfirmationDialog(
            $"Download {episodes.Count} episode(r) til:\n\n{_recordingsFolderPath}",
            "Download alle episoder",
            MessageBoxButtons.OKCancel);
        if (confirm != DialogResult.OK)
        {
            return;
        }

        await DownloadItemsAsync(episodes);
    }

    private async Task<IReadOnlyList<PlaylistItem>> ResolveSelectedSeriesEpisodesForBulkDownloadAsync()
    {
        if (_seriesList.SelectedItem is string selectedSeason
            && _seriesEpisodesBySeason.TryGetValue(selectedSeason, out var seasonEpisodes))
        {
            return seasonEpisodes.ToList();
        }

        if (_seriesList.SelectedItem is not PlaylistItem selectedSeries || selectedSeries.ItemType != PlaylistItemType.Series)
        {
            return [];
        }

        if (!string.IsNullOrWhiteSpace(selectedSeries.Url))
        {
            return [selectedSeries];
        }

        var profile = FindProfileForItem(selectedSeries);
        if (profile is null)
        {
            return [];
        }

        if (_activeSeriesItem is not null && IsSamePlaylistItem(_activeSeriesItem, selectedSeries) && _seriesEpisodesBySeason.Count > 0)
        {
            return _seriesEpisodesBySeason
                .OrderBy(x => x.Key)
                .SelectMany(x => x.Value)
                .ToList();
        }

        return (await XtreamClient.ResolveSeriesEpisodesAsync(profile.ServerUrl, profile.Username, profile.Password, selectedSeries, _appShutdownCancellation.Token)).ToList();
    }

    private async Task DownloadItemsAsync(IReadOnlyList<PlaylistItem> targets)
    {
        if (targets.Count == 0)
        {
            return;
        }

        _downloadDialogHiddenByUser = false;
        EnsureDownloadProgressDialog();
        foreach (var target in targets)
        {
            var entry = AddDownloadListEntry(target.Name);
            _downloadQueue.Enqueue(new DownloadQueueItem(target, entry));
        }

        RestoreDownloadProgressDialogFromArrow();
        if (_downloadQueueProcessing)
        {
            return;
        }

        _downloadQueueProcessing = true;
        try
        {
            using var client = new HttpClient
            {
                Timeout = Timeout.InfiniteTimeSpan
            };

            while (_downloadQueue.Count > 0)
            {
                var queued = _downloadQueue.Dequeue();
                var entry = queued.Entry;
                if (entry.CancelRequested)
                {
                    UpdateDownloadListEntry(entry, 0, "0%", "Annulleret");
                    continue;
                }

                using var cancellationSource = CancellationTokenSource.CreateLinkedTokenSource(_appShutdownCancellation.Token);
                _downloadCancellationTokenSource = cancellationSource;
                _activeDownloadEntry = entry;
                _downloadPaused = false;
                SelectDownloadEntry(entry);

                try
                {
                    var statusText = $"Downloader: {queued.Target.Name}";
                    var outputPath = GetDownloadOutputPath(queued.Target);
                    await DownloadItemToFileAsync(client, queued.Target, outputPath, cancellationSource.Token, statusText, entry);
                }
                catch (OperationCanceledException)
                {
                    UpdateDownloadListEntry(entry, entry.ProgressValue, entry.PercentText, "Annulleret");
                    _statusLabel.Text = "Download annulleret.";
                }
                catch (Exception ex)
                {
                    UpdateDownloadListEntry(entry, entry.ProgressValue, entry.PercentText, "Fejlede");
                    ShowAppMessage($"Download fejlede.\n\n{ex.Message}");
                }
                finally
                {
                    _downloadPaused = false;
                    _activeDownloadEntry = null;
                    _downloadCancellationTokenSource?.Dispose();
                    _downloadCancellationTokenSource = null;
                }
            }

            ShowTemporaryStatus(targets.Count == 1 ? "Download færdig" : "Downloads færdige", 5000);
        }
        finally
        {
            _downloadQueueProcessing = false;
            _downloadPaused = false;
            _activeDownloadEntry = null;
            _selectedDownloadEntry = null;
            _downloadCancellationTokenSource?.Dispose();
            _downloadCancellationTokenSource = null;
            KeepDownloadProgressDialogVisibleAfterDownload();
        }
    }


    private async Task DownloadItemAsync(PlaylistItem target)
    {
        await DownloadItemsAsync([target]);
    }

    private string GetDownloadOutputPath(PlaylistItem target)
    {
        Directory.CreateDirectory(_recordingsFolderPath);
        var extension = string.IsNullOrWhiteSpace(target.ContainerExtension) ? "mp4" : target.ContainerExtension!.TrimStart('.');
        var baseName = SanitizeFileName(target.Name);
        var outputPath = Path.Combine(_recordingsFolderPath, $"{baseName}.{extension}");
        if (!File.Exists(outputPath))
        {
            return outputPath;
        }

        for (var copy = 2; copy < 10000; copy++)
        {
            var candidate = Path.Combine(_recordingsFolderPath, $"{baseName} ({copy}).{extension}");
            if (!File.Exists(candidate))
            {
                return candidate;
            }
        }

        return Path.Combine(_recordingsFolderPath, $"{baseName} {DateTime.Now:yyyyMMddHHmmss}.{extension}");
    }

    private async Task DownloadItemToFileAsync(HttpClient client, PlaylistItem target, string outputPath, CancellationToken cancellationToken, string statusText, DownloadListEntry entry)
    {
        ShowDownloadProgress(0, "0%", statusText, entry);
        try
        {
            using var response = await client.GetAsync(target.Url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();
            var totalBytes = response.Content.Headers.ContentLength;
            await using var input = await response.Content.ReadAsStreamAsync(cancellationToken);
            await using var output = File.Create(outputPath);
            var buffer = new byte[1024 * 1024];
            long writtenBytes = 0;
            var bytesRead = await input.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
            while (bytesRead > 0)
            {
                await output.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
                writtenBytes += bytesRead;
                if (totalBytes.HasValue && totalBytes.Value > 0)
                {
                    var percent = (int)Math.Max(0, Math.Min(100, Math.Round(writtenBytes * 100d / totalBytes.Value)));
                    ShowDownloadProgress(percent, $"{percent}%", statusText, entry);
                }
                else
                {
                    ShowDownloadProgress(0, $"{writtenBytes / (1024d * 1024d):0.0} MB", statusText, entry);
                }

                await WaitWhileDownloadPausedAsync(cancellationToken);
                bytesRead = await input.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
            }

            ShowDownloadProgress(100, "100%", statusText, entry);
            UpdateDownloadListEntry(entry, 100, "100%", "Færdig");
        }
        catch
        {
            UpdateDownloadListEntry(entry, entry.ProgressValue, entry.PercentText, cancellationToken.IsCancellationRequested ? "Annulleret" : "Fejlede");
            if (File.Exists(outputPath))
            {
                File.Delete(outputPath);
            }

            throw;
        }
    }

    private PlaylistItem? SelectSeriesEpisode(IReadOnlyList<PlaylistItem> episodes)
    {
        return SelectSeriesEpisode(episodes, "Vælg episode", "Download");
    }

    private PlaylistItem? SelectSeriesEpisode(
        IReadOnlyList<PlaylistItem> episodes,
        string title,
        string confirmButtonText,
        bool enableRightClickDownload = false,
        Func<PlaylistItem, Task>? downloadAction = null)
    {
        using var picker = new Form
        {
            Text = title,
            Width = 560,
            Height = 480,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.SizableToolWindow,
            MinimizeBox = false,
            MaximizeBox = false
        };

        var list = new ListBox { Dock = DockStyle.Fill };
        list.Items.AddRange(episodes.Cast<object>().ToArray());
        if (list.Items.Count > 0)
        {
            list.SelectedIndex = 0;
        }
        list.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Right)
            {
                return;
            }

            var index = list.IndexFromPoint(e.Location);
            if (index >= 0)
            {
                list.SelectedIndex = index;
            }
        };

        if (enableRightClickDownload)
        {
            var episodeMenu = CreateContextMenuStrip();
            episodeMenu.Items.Add("Download", null, (_, _) =>
            {
                if (list.SelectedItem is null)
                {
                    return;
                }

                picker.DialogResult = DialogResult.OK;
                picker.Close();
            });
            list.ContextMenuStrip = episodeMenu;
        }

        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 40,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8)
        };

        var okButton = new Button { Text = confirmButtonText, AutoSize = true, DialogResult = DialogResult.OK };
        var cancelButton = new Button { Text = "Annuller", AutoSize = true, DialogResult = DialogResult.Cancel };
        var downloadButton = new Button { Text = "Download", AutoSize = true };
        downloadButton.Click += async (_, _) =>
        {
            if (downloadAction is null || list.SelectedItem is not PlaylistItem selectedEpisode)
            {
                return;
            }

            picker.Close();
            await downloadAction(selectedEpisode);
        };
        buttonPanel.Controls.Add(okButton);
        if (downloadAction is not null)
        {
            buttonPanel.Controls.Add(downloadButton);
        }
        buttonPanel.Controls.Add(cancelButton);
        picker.AcceptButton = okButton;
        picker.CancelButton = cancelButton;

        picker.Controls.Add(list);
        picker.Controls.Add(buttonPanel);
        CenterButtonTextRecursive(picker);
        ApplyDialogTheme(picker);

        return ShowInMainWindowDialog(picker) == DialogResult.OK ? list.SelectedItem as PlaylistItem : null;
    }

    private PlaylistItem? PickChannelDialog(string title, IReadOnlyList<PlaylistItem> channels)
    {
        using var picker = new Form
        {
            Text = title,
            Width = 560,
            Height = 480,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.SizableToolWindow,
            MinimizeBox = false,
            MaximizeBox = false
        };
        var list = new ListBox { Dock = DockStyle.Fill };
        list.Items.AddRange(channels.Cast<object>().ToArray());
        if (list.Items.Count > 0)
        {
            list.SelectedIndex = 0;
        }

        var buttonPanel = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 40, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8) };
        var okButton = new Button { Text = "Vælg", AutoSize = true, DialogResult = DialogResult.OK };
        var cancelButton = new Button { Text = "Annuller", AutoSize = true, DialogResult = DialogResult.Cancel };
        buttonPanel.Controls.Add(okButton);
        buttonPanel.Controls.Add(cancelButton);
        picker.AcceptButton = okButton;
        picker.CancelButton = cancelButton;
        picker.Controls.Add(list);
        picker.Controls.Add(buttonPanel);
        CenterButtonTextRecursive(picker);
        ApplyDialogTheme(picker);
        return ShowInMainWindowDialog(picker) == DialogResult.OK ? list.SelectedItem as PlaylistItem : null;
    }

    private void ShowDownloadProgress(int percent, string text, string statusText, DownloadListEntry? entry = null)
    {
        var safePercent = Math.Max(0, Math.Min(100, percent));
        var dialog = EnsureDownloadProgressDialog();
        _downloadDialogProgressBar.Value = safePercent;
        _downloadDialogProgressLabel.Text = text;
        if (entry is not null)
        {
            UpdateDownloadListEntry(entry, safePercent, text, _downloadPaused ? "Pause" : "Downloader");
        }

        _downloadDialogMinimizeButton.Enabled = true;
        _downloadDialogCancelButton.Enabled = true;
        _downloadDialogClearButton.Enabled = false;
        _downloadMinimizedButton.Visible = _downloadListEntries.Count > 0;

        PositionDownloadProgressDialog();
        if (!dialog.Visible && !_downloadDialogHiddenByUser)
        {
            dialog.Show(this);
            dialog.BringToFront();
        }
    }

    private Form EnsureDownloadProgressDialog()
    {
        if (_downloadProgressDialog is { IsDisposed: false } existingDialog)
        {
            return existingDialog;
        }

        var dialog = new NonMovableDownloadProgressForm
        {
            Text = "Downloads",
            Width = 860,
            Height = 420,
            MinimumSize = new Size(760, 360),
            FormBorderStyle = FormBorderStyle.Sizable,
            MaximizeBox = false,
            MinimizeBox = true,
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual
        };

        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(12),
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));

        _downloadDialogMinimizeButton.Text = "Skjul";
        _downloadDialogMinimizeButton.AutoSize = false;
        _downloadDialogMinimizeButton.Width = 80;
        _downloadDialogMinimizeButton.Enabled = true;
        _downloadDialogMinimizeButton.Anchor = AnchorStyles.Right | AnchorStyles.Top;
        _downloadDialogMinimizeButton.Click += (_, _) => HideDownloadProgressDialogToButton();

        _downloadListPanel.Dock = DockStyle.Fill;
        _downloadListPanel.FlowDirection = FlowDirection.TopDown;
        _downloadListPanel.WrapContents = false;
        _downloadListPanel.AutoScroll = true;
        _downloadListPanel.Margin = new Padding(0, 6, 0, 6);
        _downloadListPanel.Resize += (_, _) => ResizeDownloadRows();

        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 6, 0, 0)
        };

        _downloadDialogCancelButton.Text = "Annuller";
        _downloadDialogCancelButton.AutoSize = false;
        _downloadDialogCancelButton.Width = 120;
        _downloadDialogCancelButton.Enabled = false;
        _downloadDialogCancelButton.Click += (_, _) => CancelSelectedDownload();

        _downloadDialogClearButton.Text = "Ryd downloads";
        _downloadDialogClearButton.AutoSize = false;
        _downloadDialogClearButton.Width = 130;
        _downloadDialogClearButton.Click += (_, _) => ClearDownloadList();

        buttonPanel.Controls.Add(_downloadDialogMinimizeButton);
        buttonPanel.Controls.Add(_downloadDialogClearButton);

        content.Controls.Add(_downloadListPanel, 0, 0);
        content.SetColumnSpan(_downloadListPanel, 2);
        content.Controls.Add(buttonPanel, 0, 1);
        content.SetColumnSpan(buttonPanel, 2);
        dialog.Controls.Add(content);
        dialog.FormClosing += (_, e) =>
        {
            if (_closingDownloadProgressDialog || _isClosing || _downloadListEntries.Count == 0)
            {
                return;
            }

            e.Cancel = true;
            HideDownloadProgressDialogToButton();
        };
        dialog.FormClosed += (_, _) =>
        {
            if (ReferenceEquals(_downloadProgressDialog, dialog))
            {
                _downloadProgressDialog = null;
            }
        };

        CenterButtonTextRecursive(dialog);
        ApplyDialogTheme(dialog);
        _downloadProgressDialog = dialog;
        return dialog;
    }

    private void HideDownloadProgress()
    {
        _downloadProgressRow.Visible = false;
        _cancelDownloadButton.Enabled = false;
        _downloadProgressBar.Value = 0;
        _downloadProgressLabel.Text = "0%";
        _downloadPaused = false;
        _downloadDialogMinimizeButton.Enabled = _downloadListEntries.Count > 0;
        _downloadDialogCancelButton.Enabled = false;
        _downloadDialogClearButton.Enabled = _downloadListEntries.Count > 0;
        _downloadMinimizedButton.Visible = _downloadListEntries.Count > 0;
        _downloadDialogProgressBar.Value = 0;
        _downloadDialogProgressLabel.Text = "0%";

        if (_downloadProgressDialog is { IsDisposed: false } dialog)
        {
            dialog.Hide();
        }
    }


    private void KeepDownloadProgressDialogVisibleAfterDownload()
    {
        _downloadProgressRow.Visible = false;
        _cancelDownloadButton.Enabled = false;
        _downloadPaused = false;
        _downloadDialogMinimizeButton.Enabled = _downloadListEntries.Count > 0;
        _downloadDialogCancelButton.Enabled = false;
        _downloadDialogClearButton.Enabled = _downloadListEntries.Count > 0;
        _downloadMinimizedButton.Visible = _downloadListEntries.Count > 0;
        if (_downloadProgressDialog is { IsDisposed: false } dialog)
        {
            PositionDownloadProgressDialog();
            if (!dialog.Visible)
            {
                dialog.Show(this);
            }
            dialog.BringToFront();
        }
    }

    private DownloadListEntry AddDownloadListEntry(string title)
    {
        EnsureDownloadProgressDialog();
        var row = new Panel
        {
            Height = 52,
            Width = GetDownloadRowWidth(),
            Margin = new Padding(0),
            Padding = Padding.Empty
        };

        var nameLabel = new Label
        {
            Text = title,
            Dock = DockStyle.None,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        };
        var progressHost = new DownloadProgressBarControl
        {
            ProgressText = "Venter - 0%",
            TrackColor = _darkMode ? Color.FromArgb(34, 39, 48) : Color.FromArgb(235, 240, 248),
            FillColor = GetDownloadProgressFillColor("Venter"),
            TextColor = _darkMode ? Color.White : Color.Black
        };

        var separator = new Panel
        {
            Height = 1,
            BackColor = _darkMode ? Color.FromArgb(64, 64, 64) : Color.FromArgb(200, 200, 200)
        };
        row.Controls.Add(nameLabel);
        row.Controls.Add(progressHost);
        row.Controls.Add(separator);
        LayoutDownloadRow(row, nameLabel, progressHost, separator);
        row.Resize += (_, _) => LayoutDownloadRow(row, nameLabel, progressHost, separator);
        _downloadListPanel.Controls.Add(row);
        var entry = new DownloadListEntry(row, nameLabel, progressHost, separator);
        var rowMenu = CreateDownloadListEntryContextMenu(entry);
        row.ContextMenuStrip = rowMenu;
        nameLabel.ContextMenuStrip = rowMenu;
        progressHost.ContextMenuStrip = rowMenu;
        row.Click += (_, _) => SelectDownloadEntry(entry);
        foreach (Control child in row.Controls)
        {
            child.Click += (_, _) => SelectDownloadEntry(entry);
        }

        _downloadListEntries.Add(entry);
        ApplyThemeRecursive(row, _darkMode ? DarkPanel : SystemColors.Control, _darkMode ? DarkText : SystemColors.ControlText);
        progressHost.TrackColor = _darkMode ? Color.FromArgb(34, 39, 48) : Color.FromArgb(235, 240, 248);
        progressHost.TextColor = _darkMode ? Color.White : Color.Black;
        nameLabel.ForeColor = _darkMode ? DarkText : SystemColors.ControlText;
        separator.BackColor = _darkMode ? Color.FromArgb(64, 64, 64) : Color.FromArgb(200, 200, 200);
        ApplyDownloadRowSelectionColors(entry, selected: false);
        _downloadMinimizedButton.Visible = true;
        _downloadDialogClearButton.Enabled = _downloadCancellationTokenSource is null;
        return entry;
    }

    private int GetDownloadRowWidth()
    {
        return GetDownloadListAvailableWidth();
    }

    private int GetDownloadListAvailableWidth()
    {
        return Math.Max(420, _downloadListPanel.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 8);
    }

    private void ResizeDownloadRows()
    {
        foreach (var entry in _downloadListEntries)
        {
            entry.Row.Width = GetDownloadRowWidth();
            LayoutDownloadRow(entry.Row, entry.TitleLabel, entry.ProgressHost, entry.Separator);
            entry.ProgressHost.Invalidate();
        }
    }

    private static void LayoutDownloadRow(Control row, Control titleLabel, Control progressHost, Control separator)
    {
        var width = Math.Max(0, row.ClientSize.Width);
        titleLabel.Bounds = new Rectangle(0, 4, width, 22);
        var progressWidth = Math.Max(120, width - 32);
        progressHost.Bounds = new Rectangle(16, 30, progressWidth, 16);
        separator.Bounds = new Rectangle(0, row.Height - 1, width, 1);
    }

    private static void UpdateDownloadListEntry(DownloadListEntry entry, int percent, string percentText, string statusText)
    {
        entry.ProgressValue = Math.Max(0, Math.Min(100, percent));
        entry.PercentText = percentText;
        entry.ProgressHost.ProgressValue = entry.ProgressValue;
        entry.ProgressHost.ProgressText = $"{statusText} - {percentText}";
        entry.ProgressHost.FillColor = GetDownloadProgressFillColor(statusText);
        entry.ProgressHost.Invalidate();
    }

    private static Color GetDownloadProgressFillColor(string statusText)
    {
        if (string.Equals(statusText, "Annulleret", StringComparison.OrdinalIgnoreCase))
        {
            return Color.FromArgb(190, 60, 60);
        }

        if (string.Equals(statusText, "Færdig", StringComparison.OrdinalIgnoreCase))
        {
            return Color.FromArgb(60, 150, 80);
        }

        if (string.Equals(statusText, "Pause", StringComparison.OrdinalIgnoreCase))
        {
            return Color.FromArgb(210, 170, 45);
        }

        return Color.FromArgb(80, 130, 190);
    }

    private ContextMenuStrip CreateDownloadListEntryContextMenu(DownloadListEntry entry)
    {
        var menu = CreateContextMenuStrip();
        menu.Items.Add("Annuller", null, (_, _) =>
        {
            SelectDownloadEntry(entry);
            CancelSelectedDownload();
        });
        menu.Items.Add("Pause", null, (_, _) =>
        {
            SelectDownloadEntry(entry);
            ToggleSelectedDownloadPause();
        });
        menu.Opening += (_, _) =>
        {
            if (menu.Items.Count < 2)
            {
                return;
            }

            menu.Items[0].Enabled = !entry.CancelRequested && _downloadCancellationTokenSource is not null;
            menu.Items[1].Text = _downloadPaused && ReferenceEquals(entry, _activeDownloadEntry) ? "Genoptag" : "Pause";
            menu.Items[1].Enabled = ReferenceEquals(entry, _activeDownloadEntry) && _downloadCancellationTokenSource is not null && !entry.CancelRequested;
        };
        return menu;
    }

    private void SelectDownloadEntry(DownloadListEntry entry)
    {
        _selectedDownloadEntry = entry;
        foreach (var listEntry in _downloadListEntries)
        {
            ApplyDownloadRowSelectionColors(listEntry, ReferenceEquals(listEntry, entry));
        }

        _downloadDialogCancelButton.Enabled = _downloadCancellationTokenSource is not null && !entry.CancelRequested;
    }

    private void ApplyDownloadRowSelectionColors(DownloadListEntry entry, bool selected)
    {
        var rowBackColor = selected
            ? Color.FromArgb(64, 64, 64)
            : (_darkMode ? DarkPanel : SystemColors.Control);
        entry.Row.BackColor = rowBackColor;
        entry.TitleLabel.BackColor = rowBackColor;
        entry.TitleLabel.ForeColor = _darkMode || selected ? Color.White : SystemColors.ControlText;
        entry.Separator.BackColor = _darkMode ? Color.FromArgb(64, 64, 64) : Color.FromArgb(200, 200, 200);
    }

    private void CancelSelectedDownload()
    {
        var entry = _selectedDownloadEntry ?? _activeDownloadEntry;
        if (entry is null)
        {
            CancelActiveDownloadImmediately();
            return;
        }

        entry.CancelRequested = true;
        UpdateDownloadListEntry(entry, entry.ProgressValue, entry.PercentText, "Annulleret");
        if (ReferenceEquals(entry, _activeDownloadEntry))
        {
            CancelActiveDownloadImmediately();
        }

        SelectDownloadEntry(entry);
    }

    private void ToggleSelectedDownloadPause()
    {
        if (_selectedDownloadEntry is null || !ReferenceEquals(_selectedDownloadEntry, _activeDownloadEntry))
        {
            return;
        }

        _downloadPaused = !_downloadPaused;
        UpdateDownloadListEntry(_selectedDownloadEntry, _selectedDownloadEntry.ProgressValue, _selectedDownloadEntry.PercentText, _downloadPaused ? "Pause" : "Downloader");
    }

    private void ClearDownloadList()
    {
        if (_downloadCancellationTokenSource is not null)
        {
            return;
        }

        foreach (var entry in _downloadListEntries)
        {
            _downloadListPanel.Controls.Remove(entry.Row);
            entry.Row.Dispose();
        }

        _downloadListEntries.Clear();
        _selectedDownloadEntry = null;
        _activeDownloadEntry = null;
        _downloadDialogHiddenByUser = false;
        _downloadMinimizedButton.Visible = false;
        _downloadDialogClearButton.Enabled = false;
        if (_downloadProgressDialog is { IsDisposed: false } dialog)
        {
            dialog.Hide();
        }
    }

    private void HideDownloadProgressDialogToButton()
    {
        if (_downloadProgressDialog is { IsDisposed: false } dialog)
        {
            dialog.Hide();
        }

        _downloadDialogHiddenByUser = true;
        PositionDownloadMinimizedButton();
        _downloadMinimizedButton.Visible = _downloadListEntries.Count > 0;
        _downloadMinimizedButton.BringToFront();
    }

    private void MinimizeDownloadProgressDialogToArrow()
    {
        HideDownloadProgressDialogToButton();
    }

    private void RestoreDownloadProgressDialogFromArrow()
    {
        if (_downloadListEntries.Count == 0)
        {
            _downloadMinimizedButton.Visible = false;
            return;
        }

        var dialog = EnsureDownloadProgressDialog();
        PositionDownloadProgressDialog();
        _downloadDialogHiddenByUser = false;
        _downloadMinimizedButton.Visible = _downloadListEntries.Count > 0;
        if (!dialog.Visible)
        {
            dialog.Show(this);
        }

        dialog.BringToFront();
    }

    private void PositionDownloadProgressDialog()
    {
        if (_downloadProgressDialog is not { IsDisposed: false } dialog || !_appLogoHost.IsHandleCreated)
        {
            return;
        }

        var hostBottomRight = _appLogoHost.PointToScreen(new Point(_appLogoHost.ClientSize.Width, _appLogoHost.ClientSize.Height));
        var screen = Screen.FromControl(this).WorkingArea;
        var x = Math.Max(screen.Left, Math.Min(hostBottomRight.X - dialog.Width - 8, screen.Right - dialog.Width));
        var y = Math.Max(screen.Top, Math.Min(hostBottomRight.Y + 4, screen.Bottom - dialog.Height));
        dialog.Location = new Point(x, y);
    }

    private async Task WaitWhileDownloadPausedAsync(CancellationToken cancellationToken)
    {
        while (_downloadPaused)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Delay(100, cancellationToken);
        }
    }

    private void CancelActiveDownloadImmediately()
    {
        _downloadPaused = false;
        _downloadDialogMinimizeButton.Enabled = _downloadListEntries.Count > 0;
        _downloadDialogCancelButton.Enabled = false;
        _downloadDialogClearButton.Enabled = _downloadListEntries.Count > 0;
        _downloadMinimizedButton.Visible = _downloadListEntries.Count > 0;
        _downloadCancellationTokenSource?.Cancel();
    }

    private static string SanitizeFileName(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(c, '_');
        }
        return string.IsNullOrWhiteSpace(name) ? "video" : name;
    }

    private void UpdatePlaybackProgress()
    {
        if (!_isSeekableContent)
        {
            return;
        }

        var length = _mediaPlayer.Length;
        var time = _mediaPlayer.Time;
        if (length <= 0)
        {
            return;
        }

        if (!_isScrubbing)
        {
            var progress = (int)Math.Max(0, Math.Min(1000, Math.Round((double)time / length * 1000)));
            _progressSlider.Value = progress;
        }

        ApplyPendingResumePosition(length);
        TrackCurrentEpisodeProgress(time, length);
        _progressLabel.Text = $"{FormatTime(_mediaPlayer.Time)} / {FormatTime(length)}";
    }

    private static string FormatTime(long milliseconds)
    {
        var totalSeconds = Math.Max(0, milliseconds / 1000);
        var ts = TimeSpan.FromSeconds(totalSeconds);
        return ts.TotalHours >= 1
            ? $"{(int)ts.TotalHours:00}:{ts.Minutes:00}:{ts.Seconds:00}"
            : $"{ts.Minutes:00}:{ts.Seconds:00}";
    }

    private void UpdateNormalVideoSurfaceBounds()
    {
        if (_fullscreenForm is not null || !ReferenceEquals(_videoSurfacePanel.Parent, _videoHost))
        {
            return;
        }

        var reservedHeight = GetVisibleBottomControlHeight(_playerControls)
            + GetVisibleBottomControlHeight(_downloadProgressRow)
            + GetVisibleBottomControlHeight(_statusLabel);
        var videoHeight = Math.Max(0, _videoHost.ClientSize.Height - reservedHeight);
        var targetBounds = GetTargetVideoSurfaceBounds(_videoHost.ClientSize.Width, videoHeight);
        if (_videoSurfacePanel.Bounds != targetBounds)
        {
            _videoSurfacePanel.Bounds = targetBounds;
        }

        if (_videoHost.Controls.GetChildIndex(_videoSurfacePanel) != _videoHost.Controls.Count - 1)
        {
            _videoSurfacePanel.SendToBack();
        }

        PositionHeaderImageButtons();
        if (_tvGuideButton.Parent is not null && _playbackButtonsContainer.IsHandleCreated)
        {
            PositionPlaybackTvGuideButton(_playbackButtonsFlow.Padding.Top);
        }
    }

    private static Rectangle GetTargetVideoSurfaceBounds(int availableWidth, int availableHeight)
    {
        if (availableWidth <= 0 || availableHeight <= 0)
        {
            return new Rectangle(0, 0, Math.Max(0, availableWidth), Math.Max(0, availableHeight));
        }

        const double targetAspectRatio = 16d / 9d;
        var targetWidth = Math.Min(availableWidth, (int)Math.Round(availableHeight * targetAspectRatio));
        var targetLeft = Math.Max(0, (availableWidth - targetWidth) / 2);
        return new Rectangle(targetLeft, 0, targetWidth, availableHeight);
    }

    private int GetVisibleBottomControlHeight(Control control)
    {
        return ReferenceEquals(control.Parent, _videoHost) && control.Visible ? control.Height : 0;
    }

    private void ToggleVideoFullscreen()
    {
        if (_fullscreenForm is null)
        {
            EnterVideoFullscreen();
        }
        else
        {
            ExitVideoFullscreen();
        }
    }

    private void UpdateFullscreenButtonText()
    {
        _fullscreenButton.Text = _fullscreenForm is null ? L("Fuld skærm", "Fullscreen") : L("Luk fuld skærm", "Exit fullscreen");
        ConfigureFullscreenButton();
        ApplyPlaybackButtonImage(_fullscreenButton, _fullscreenForm is null ? FullscreenButtonImageFileName : ExitFullscreenButtonImageFileName, _fullscreenForm is null ? L("Fuld skærm", "Fullscreen") : L("Luk fuld skærm", "Exit fullscreen"));
        RecenterPlaybackButtons();
    }

    private void EnterVideoFullscreen()
    {
        var surfaceControl = GetActiveFullscreenSurfaceControl();
        _fullscreenSurfaceControl = surfaceControl;
        _videoOriginalParent = surfaceControl.Parent;
        _playerControlsOriginalParent = _playerControls.Parent;
        _videoOriginalChildIndex = _videoOriginalParent?.Controls.GetChildIndex(surfaceControl) ?? -1;
        _playerControlsOriginalChildIndex = _playerControlsOriginalParent?.Controls.GetChildIndex(_playerControls) ?? -1;
        surfaceControl.Parent?.Controls.Remove(surfaceControl);
        _playerControls.Parent?.Controls.Remove(_playerControls);

        var fullscreenForm = new FullscreenVideoForm
        {
            FormBorderStyle = FormBorderStyle.None,
            WindowState = FormWindowState.Maximized,
            BackColor = Color.Black,
            TopMost = true,
            KeyPreview = true,
            HandleShortcut = HandlePlaybackShortcut
        };
        _fullscreenForm = fullscreenForm;
        UpdateTvGuideButtonVisibility();
        RegisterFullscreenActivityHandlers(fullscreenForm);
        fullscreenForm.Controls.Add(surfaceControl);
        fullscreenForm.Controls.Add(_playerControls);
        surfaceControl.Dock = DockStyle.Fill;
        _playerControls.Dock = DockStyle.Bottom;
        _fullscreenControlsLastShownUtc = DateTime.UtcNow;
        ShowFullscreenCursorIfHidden();
        _playerControls.Visible = true;
        _playerControls.BringToFront();
        fullscreenForm.MouseDoubleClick += (_, e) => HandleVideoDoubleClickForFullscreen(e.Button);
        fullscreenForm.FormClosed += (_, _) =>
        {
            if (ReferenceEquals(_fullscreenForm, fullscreenForm))
            {
                ExitVideoFullscreen(closeForm: false);
            }
        };
        fullscreenForm.Show();
        UpdateFullscreenButtonText();
        _lastFullscreenPointerPosition = Cursor.Position;
        _fullscreenPointerPollTimer.Start();
        ShowFullscreenControlsTemporarily();
        fullscreenForm.Focus();
    }

    private void ExitVideoFullscreen(bool closeForm = true)
    {
        _fullscreenControlsHideTimer.Stop();
        _fullscreenPointerPollTimer.Stop();
        ShowFullscreenCursorIfHidden();
        var fullscreenForm = _fullscreenForm;
        _fullscreenForm = null;
        UpdateFullscreenButtonText();

        var surfaceControl = _fullscreenSurfaceControl ?? _videoView;
        if (ReferenceEquals(surfaceControl, _localPictureViewer))
        {
            StopLocalPictureSlideshow(updateControls: false);
        }

        fullscreenForm?.Controls.Remove(_playerControls);
        fullscreenForm?.Controls.Remove(surfaceControl);
        RestoreControlToOriginalParent(surfaceControl, _videoOriginalParent, _videoOriginalChildIndex);
        RestoreControlToOriginalParent(_playerControls, _playerControlsOriginalParent, _playerControlsOriginalChildIndex);
        surfaceControl.Dock = DockStyle.Fill;
        _playerControls.Dock = DockStyle.Bottom;
        _playerControls.Visible = true;
        _playerControls.BringToFront();
        UpdateTvGuideButtonVisibility();
        UpdateNormalVideoSurfaceBounds();
        _videoOriginalParent = null;
        _playerControlsOriginalParent = null;
        _fullscreenSurfaceControl = null;
        _videoOriginalChildIndex = -1;
        _playerControlsOriginalChildIndex = -1;

        if (fullscreenForm is not null && !fullscreenForm.IsDisposed)
        {
            if (closeForm)
            {
                fullscreenForm.Close();
            }

            fullscreenForm.Dispose();
        }

        KeepMainWindowInForegroundAfterFullscreen();
    }

    private void KeepMainWindowInForegroundAfterFullscreen()
    {
        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }

        if (WindowState == FormWindowState.Minimized)
        {
            WindowState = FormWindowState.Normal;
        }

        Show();
        BringToFront();
        Activate();
        SetForegroundWindow(Handle);
    }

    private Control GetActiveFullscreenSurfaceControl()
    {
        if (_castImageBox.Visible)
        {
            return _castImageBox;
        }

        if (_localPictureViewer.Visible)
        {
            return _localPictureViewer;
        }

        return _videoView;
    }

    private static void RestoreControlToOriginalParent(Control control, Control? parent, int childIndex)
    {
        if (parent is null || parent.IsDisposed)
        {
            return;
        }

        parent.Controls.Add(control);
        if (childIndex >= 0 && childIndex < parent.Controls.Count)
        {
            parent.Controls.SetChildIndex(control, childIndex);
        }
    }

    private bool HandlePlaybackShortcut(Keys keyCode)
    {
        if (IsPlaybackInputSuppressedByModalWindow())
        {
            return false;
        }

        if (_localPictureViewer.Visible)
        {
            switch (keyCode)
            {
                case Keys.F:
                    ToggleLocalPictureFullscreen();
                    return true;
                case Keys.Left:
                    ShowAdjacentLocalPicture(-1);
                    return true;
                case Keys.Right:
                    ShowAdjacentLocalPicture(1);
                    return true;
                case Keys.Space when _localPictureSlideshowActive:
                    ToggleLocalPictureSlideshowPause();
                    return true;
            }
        }

        if (_fullscreenForm is not null)
        {
            switch (keyCode)
            {
                case Keys.Escape:
                case Keys.F:
                    ToggleVideoFullscreen();
                    return true;
                case Keys.Space:
                    TogglePlayPause();
                    ShowFullscreenControlsTemporarily();
                    return true;
                case Keys.Left:
                    SeekPlaybackBy(TimeSpan.FromSeconds(-5));
                    ShowFullscreenControlsTemporarily();
                    return true;
                case Keys.Right:
                    SeekPlaybackBy(TimeSpan.FromSeconds(5));
                    ShowFullscreenControlsTemporarily();
                    return true;
                default:
                    return false;
            }
        }

        if (IsTextInputFocused())
        {
            _playbackWindowHasShortcutFocus = false;
            return false;
        }

        if (!ContainsFocus && !_playbackWindowHasShortcutFocus)
        {
            return false;
        }

        switch (keyCode)
        {
            case Keys.F:
                ToggleVideoFullscreenSafe();
                return true;
            case Keys.Space when _currentPlayingItem is not null:
                TogglePlayPause();
                return true;
            case Keys.Left when _currentPlayingItem is not null:
                SeekPlaybackBy(TimeSpan.FromSeconds(-5));
                return true;
            case Keys.Right when _currentPlayingItem is not null:
                SeekPlaybackBy(TimeSpan.FromSeconds(5));
                return true;
            default:
                return false;
        }
    }

    private void FocusPlaybackWindowForShortcuts()
    {
        _playbackWindowHasShortcutFocus = true;
        if (!IsDisposed && IsHandleCreated)
        {
            Activate();
            _videoHost.Focus();
        }
    }

    private bool IsTextInputFocused()
    {
        var focused = FindFocusedControl(this);
        return focused is TextBoxBase or ComboBox;
    }

    private static Control? FindFocusedControl(Control parent)
    {
        if (parent.Focused)
        {
            return parent;
        }

        foreach (Control child in parent.Controls)
        {
            var focused = FindFocusedControl(child);
            if (focused is not null)
            {
                return focused;
            }
        }

        return null;
    }

    private void SeekPlaybackBy(TimeSpan delta)
    {
        var length = _mediaPlayer.Length;
        if (length <= 0)
        {
            return;
        }

        var target = Math.Max(0, Math.Min(length, _mediaPlayer.Time + (long)delta.TotalMilliseconds));
        _mediaPlayer.Time = target;
        UpdatePlaybackProgress();
    }

    private void RegisterFullscreenActivityHandlers(Control control)
    {
        control.MouseMove += (_, _) => HandleFullscreenPointerActivity();
        control.MouseDown += (_, _) => HandleFullscreenPointerActivity();
        control.MouseWheel += (_, _) => HandleFullscreenPointerActivity();
        foreach (Control child in control.Controls)
        {
            RegisterFullscreenActivityHandlers(child);
        }
    }

    private void DetectPlaybackMouseClicks()
    {
        if (IsPlaybackInputSuppressedByModalWindow())
        {
            _lastPlaybackLeftButtonDown = (Control.MouseButtons & MouseButtons.Left) == MouseButtons.Left;
            return;
        }

        var isLeftButtonDown = (Control.MouseButtons & MouseButtons.Left) == MouseButtons.Left;
        if (!_lastPlaybackLeftButtonDown && isLeftButtonDown && IsCursorOverVideoSurface())
        {
            FocusPlaybackWindowForShortcuts();
            HandlePlaybackPointerClick();
        }

        _lastPlaybackLeftButtonDown = isLeftButtonDown;
    }

    private void HandlePlaybackPointerClick()
    {
        var now = DateTime.UtcNow;
        var point = Cursor.Position;
        var doubleClickSize = SystemInformation.DoubleClickSize;
        var isDoubleClick = (now - _lastPlaybackClickUtc).TotalMilliseconds <= SystemInformation.DoubleClickTime
            && Math.Abs(point.X - _lastPlaybackClickPosition.X) <= doubleClickSize.Width
            && Math.Abs(point.Y - _lastPlaybackClickPosition.Y) <= doubleClickSize.Height;

        _lastPlaybackClickUtc = now;
        _lastPlaybackClickPosition = point;
        if (!isDoubleClick)
        {
            _playbackSingleClickTimer.Stop();
            _playbackSingleClickTimer.Start();
            return;
        }

        _playbackSingleClickTimer.Stop();
        _lastPlaybackClickUtc = DateTime.MinValue;
        ToggleVideoFullscreenSafe();
    }

    private void HandlePlaybackSingleClickTimerTick()
    {
        _playbackSingleClickTimer.Stop();
        if (_currentPlayingItem is not null)
        {
            TogglePlayPause();
        }
    }

    private void DetectFullscreenPointerMovement()
    {
        if (_fullscreenForm is null)
        {
            _fullscreenPointerPollTimer.Stop();
            return;
        }

        var currentPosition = Cursor.Position;
        if (currentPosition == _lastFullscreenPointerPosition)
        {
            return;
        }

        _lastFullscreenPointerPosition = currentPosition;
        ShowFullscreenControlsTemporarily();
    }

    private void HandleFullscreenPointerActivity()
    {
        if (_fullscreenForm is null)
        {
            return;
        }

        var currentPosition = Cursor.Position;
        if (currentPosition == _lastFullscreenPointerPosition)
        {
            return;
        }

        _lastFullscreenPointerPosition = currentPosition;
        ShowFullscreenControlsTemporarily();
    }

    private void ShowFullscreenControlsTemporarily()
    {
        if (_fullscreenForm is null)
        {
            return;
        }

        _fullscreenControlsLastShownUtc = DateTime.UtcNow;
        ShowFullscreenCursorIfHidden();
        _playerControls.Visible = true;
        _playerControls.BringToFront();
        _fullscreenControlsHideTimer.Stop();
        _fullscreenControlsHideTimer.Interval = FullscreenControlsAutoHideMilliseconds;
        _fullscreenControlsHideTimer.Start();
    }

    private void HideFullscreenControlsAfterInactivity()
    {
        _fullscreenControlsHideTimer.Stop();
        if (_fullscreenForm is null)
        {
            return;
        }

        var elapsedMilliseconds = (DateTime.UtcNow - _fullscreenControlsLastShownUtc).TotalMilliseconds;
        if (elapsedMilliseconds < FullscreenControlsAutoHideMilliseconds)
        {
            _fullscreenControlsHideTimer.Interval = Math.Max(1, FullscreenControlsAutoHideMilliseconds - (int)elapsedMilliseconds);
            _fullscreenControlsHideTimer.Start();
            return;
        }

        _playerControls.Visible = false;
        HideFullscreenCursorIfVisible();
    }

    private void HideFullscreenCursorIfVisible()
    {
        if (_fullscreenCursorHidden)
        {
            return;
        }

        Cursor.Hide();
        _fullscreenCursorHidden = true;
    }

    private void ShowFullscreenCursorIfHidden()
    {
        if (!_fullscreenCursorHidden)
        {
            return;
        }

        Cursor.Show();
        _fullscreenCursorHidden = false;
    }

    private void ToggleVideoFullscreenSafe()
    {
        var now = DateTime.UtcNow;
        if ((now - _lastFullscreenToggleUtc).TotalMilliseconds < 250)
        {
            return;
        }

        _playbackSingleClickTimer.Stop();
        _lastFullscreenToggleUtc = now;
        ToggleVideoFullscreen();
    }

    private bool HandleGlobalPlaybackDoubleClick()
    {
        if (!IsCursorOverVideoSurface())
        {
            return false;
        }

        ToggleVideoFullscreenSafe();
        return true;
    }

    private bool IsCursorOverVideoSurface()
    {
        if (IsPlaybackInputSuppressedByModalWindow() || _sportsBrowserPanel.Visible)
        {
            return false;
        }

        var cursor = Cursor.Position;
        if (IsCursorOverVisibleControl(_playerControls, cursor)
            || IsCursorOverVisibleControl(_downloadProgressRow, cursor)
            || IsCursorOverVisibleControl(_statusLabel, cursor))
        {
            return false;
        }

        if (_fullscreenForm is not null)
        {
            return IsCursorOverVisibleControl(_fullscreenForm, cursor);
        }

        return IsCursorOverVisibleControl(_videoSurfacePanel, cursor);
    }

    private static bool IsCursorOverVisibleControl(Control control, Point cursor)
    {
        return control.Visible
            && !control.IsDisposed
            && control.RectangleToScreen(control.ClientRectangle).Contains(cursor);
    }

    private bool IsAnySettingsMenuDropDownOpen()
    {
        return IsDropDownOpen(_settingsMenu);
    }

    private static bool IsDropDownOpen(ToolStripDropDownItem item)
    {
        if (item.DropDown.Visible)
        {
            return true;
        }

        foreach (ToolStripItem child in item.DropDownItems)
        {
            if (child is ToolStripDropDownItem dropDownItem && IsDropDownOpen(dropDownItem))
            {
                return true;
            }
        }

        return false;
    }

    private void SuppressPlaybackPointerInputBriefly()
    {
        _suppressPlaybackPointerInputUntilUtc = DateTime.UtcNow.AddMilliseconds(350);
        _lastPlaybackClickUtc = DateTime.MinValue;
        _playbackSingleClickTimer.Stop();
    }

    private bool IsPlaybackInputSuppressedByModalWindow()
    {
        if (DateTime.UtcNow < _suppressPlaybackPointerInputUntilUtc || IsAnySettingsMenuDropDownOpen())
        {
            return true;
        }

        foreach (Form form in Application.OpenForms)
        {
            if (!form.Visible
                || ReferenceEquals(form, this)
                || ReferenceEquals(form, _fullscreenForm)
                || ReferenceEquals(form, _playbackHoverMenu))
            {
                continue;
            }

            return true;
        }

        var activeForm = Form.ActiveForm;
        if (activeForm is not null
            && !ReferenceEquals(activeForm, this)
            && !ReferenceEquals(activeForm, _fullscreenForm)
            && !ReferenceEquals(activeForm, _playbackHoverMenu))
        {
            return true;
        }

        var foregroundWindow = GetForegroundWindow();
        return foregroundWindow != IntPtr.Zero && !IsPlaybackWindowHandle(foregroundWindow);
    }

    private bool IsPlaybackWindowHandle(IntPtr handle)
    {
        if (handle == IntPtr.Zero)
        {
            return false;
        }

        if (IsHandleCreated && (handle == Handle || IsChild(Handle, handle)))
        {
            return true;
        }

        if (_fullscreenForm is not null
            && !_fullscreenForm.IsDisposed
            && _fullscreenForm.IsHandleCreated
            && (handle == _fullscreenForm.Handle || IsChild(_fullscreenForm.Handle, handle)))
        {
            return true;
        }

        return _playbackHoverMenu is { IsDisposed: false, IsHandleCreated: true }
            && (handle == _playbackHoverMenu.Handle || IsChild(_playbackHoverMenu.Handle, handle));
    }

    private void HandleVideoDoubleClickForFullscreen(MouseButtons button)
    {
        if (button == MouseButtons.Left && IsCursorOverVideoSurface())
        {
            ToggleVideoFullscreenSafe();
        }
    }

    private void BuildDefaultTrackMenus()
    {
        _subtitleDefaultsMenu.DropDownItems.Clear();
        AddSubtitleDefaultSubMenu(_subtitleDefaultsMenu, "Kanaler", value => _defaultChannelSubtitle = value, () => _defaultChannelSubtitle);
        AddSubtitleDefaultSubMenu(_subtitleDefaultsMenu, "Film", value => _defaultMovieSubtitle = value, () => _defaultMovieSubtitle);
        AddSubtitleDefaultSubMenu(_subtitleDefaultsMenu, "Serier", value => _defaultSeriesSubtitle = value, () => _defaultSeriesSubtitle);

        _audioDefaultsMenu.DropDownItems.Clear();
        AddAudioDefaultSubMenu(_audioDefaultsMenu, "Film", value => _defaultMovieAudio = value, () => _defaultMovieAudio);
        AddAudioDefaultSubMenu(_audioDefaultsMenu, "Serier", value => _defaultSeriesAudio = value, () => _defaultSeriesAudio);
        ApplyDefaultTrackMenuTheme();
    }

    private void ApplyDefaultTrackMenuTheme()
    {
        var fore = _darkMode ? DarkText : SystemColors.ControlText;
        foreach (var menu in new[] { _subtitleDefaultsMenu, _audioDefaultsMenu })
        {
            ApplyDefaultTrackMenuTheme(menu, fore);
        }
    }

    private void ApplyDefaultTrackMenuTheme(ToolStripMenuItem menu, Color fore)
    {
        menu.ForeColor = fore;
        menu.DropDown.BackColor = _darkMode ? DarkPanel : SystemColors.Control;
        menu.DropDown.ForeColor = fore;
        menu.DropDown.Renderer = _darkMode
            ? new ToolStripProfessionalRenderer(new DarkColorTable())
            : new ToolStripProfessionalRenderer(new ProfessionalColorTable());

        foreach (ToolStripItem child in menu.DropDownItems)
        {
            child.ForeColor = fore;
            if (child is ToolStripMenuItem childMenu)
            {
                ApplyDefaultTrackMenuTheme(childMenu, fore);
            }
        }
    }

    private void AddSubtitleDefaultSubMenu(ToolStripMenuItem parent, string title, Action<string> setValue, Func<string> getValue)
    {
        var menu = new ToolStripMenuItem(title);
        foreach (var value in new[] { "Dansk", "Engelsk", "Ingen" })
        {
            var item = new ToolStripMenuItem(value == "Ingen" ? "Ingen undertekster" : value) { CheckOnClick = true };
            item.Click += (_, _) =>
            {
                setValue(value);
                SaveState();
                BuildDefaultTrackMenus();
            };
            item.Checked = string.Equals(getValue(), value, StringComparison.OrdinalIgnoreCase);
            menu.DropDownItems.Add(item);
        }
        parent.DropDownItems.Add(menu);
    }

    private void AddAudioDefaultSubMenu(ToolStripMenuItem parent, string title, Action<string> setValue, Func<string> getValue)
    {
        var menu = new ToolStripMenuItem(title);
        foreach (var value in new[] { "Dansk", "Engelsk" })
        {
            var item = new ToolStripMenuItem(value == "Ingen" ? "Ingen undertekster" : value) { CheckOnClick = true };
            item.Click += (_, _) =>
            {
                setValue(value);
                SaveState();
                BuildDefaultTrackMenus();
            };
            item.Checked = string.Equals(getValue(), value, StringComparison.OrdinalIgnoreCase);
            menu.DropDownItems.Add(item);
        }
        parent.DropDownItems.Add(menu);
    }

    private void ApplyDefaultTracksForCurrentItem()
    {
        if (_currentPlayingItem is null)
        {
            return;
        }

        var subtitlePreference = _currentPlayingItem.ItemType switch
        {
            PlaylistItemType.Live or PlaylistItemType.Favorite => _defaultChannelSubtitle,
            PlaylistItemType.Movie => _defaultMovieSubtitle,
            PlaylistItemType.Series => _defaultSeriesSubtitle,
            _ => "Ingen"
        };
        ApplySubtitlePreference(subtitlePreference);

        if (_currentPlayingItem.ItemType is PlaylistItemType.Movie or PlaylistItemType.Series)
        {
            ApplyAudioPreference(_currentPlayingItem.ItemType == PlaylistItemType.Movie ? _defaultMovieAudio : _defaultSeriesAudio);
        }
    }

    private void ApplySubtitlePreference(string preference)
    {
        if (string.Equals(preference, "Ingen", StringComparison.OrdinalIgnoreCase))
        {
            _mediaPlayer.SetSpu(-1);
            return;
        }

        var track = FindLanguageTrack(_subtitleTracks, preference);
        _mediaPlayer.SetSpu(track?.Id ?? -1);
    }

    private void ApplyAudioPreference(string preference)
    {
        var preferred = FindLanguageTrack(_audioTracks, preference)
            ?? (string.Equals(preference, "Dansk", StringComparison.OrdinalIgnoreCase) ? FindLanguageTrack(_audioTracks, "Engelsk") : null);
        if (preferred is not null)
        {
            _mediaPlayer.SetAudioTrack(preferred.Id);
        }
    }

    private static TrackOption? FindLanguageTrack(IEnumerable<TrackOption> tracks, string language)
    {
        var needles = string.Equals(language, "Dansk", StringComparison.OrdinalIgnoreCase)
            ? new[] { "dansk", "danish", " dan", " da" }
            : new[] { "engelsk", "english", " eng", " en" };
        return tracks.FirstOrDefault(track => needles.Any(needle => track.Name.Contains(needle, StringComparison.OrdinalIgnoreCase)));
    }

    private async Task RefreshPlayerTracksAsync()
    {
        await Task.Delay(350);

        var subtitleTracks = _mediaPlayer.SpuDescription?.ToArray() ?? [];
        var audioTracks = _mediaPlayer.AudioTrackDescription?.ToArray() ?? [];

        _subtitleTracks = [new TrackOption(-1, "Ingen"), .. subtitleTracks.Select(track => new TrackOption(track.Id, track.Name))];
        _audioTracks = [.. audioTracks.Select(track => new TrackOption(track.Id, track.Name))];
        ApplyDefaultTracksForCurrentItem();
        UpdatePlaybackControlVisibility();
    }

    private void ShowSubtitleMenu()
    {
        var menu = CreateContextMenuStrip();
        var loadSubtitleItem = new ToolStripMenuItem(L("Indlæs undertekstfil", "Load subtitle file"))
        {
            Font = new Font(menu.Font, FontStyle.Bold)
        };
        loadSubtitleItem.Click += (_, _) => LoadExternalSubtitleFile();
        menu.Items.Add(loadSubtitleItem);
        menu.Items.Add(new ToolStripSeparator());

        if (_subtitleTracks.Count == 0)
        {
            menu.Items.Add("Ingen undertekster fundet").Enabled = false;
        }
        else
        {
            var currentSpu = _mediaPlayer.Spu;
            foreach (var track in _subtitleTracks)
            {
                var item = new ToolStripMenuItem(track.Name);
                item.Click += (_, _) => _mediaPlayer.SetSpu(track.Id);
                if (track.Id == currentSpu)
                {
                    item.Checked = true;
                }
                menu.Items.Add(item);
            }
        }

        menu.Show(_subtitleButton, new Point(0, _subtitleButton.Height));
    }



    private void LoadExternalSubtitleFile()
    {
        using var dialog = new OpenFileDialog
        {
            Title = L("Indlæs undertekstfil", "Load subtitle file"),
            Filter = "SRT (*.srt)|*.srt",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.FileName))
        {
            return;
        }

        try
        {
            _mediaPlayer.AddSlave(MediaSlaveType.Subtitle, new Uri(dialog.FileName).AbsoluteUri, true);
            ShowTemporaryStatus(L("Undertekstfil indlæst", "Subtitle file loaded"), 3000);
        }
        catch (Exception ex)
        {
            ShowAppMessage(this, $"{L("Undertekstfilen kunne ikke indlæses", "The subtitle file could not be loaded")}: {ex.Message}", L("Undertekster", "Subtitles"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ShowAudioMenu()
    {
        var menu = CreateContextMenuStrip();
        if (_audioTracks.Count == 0)
        {
            menu.Items.Add("Ingen lydspor fundet").Enabled = false;
        }
        else
        {
            var currentAudioTrack = _mediaPlayer.AudioTrack;
            foreach (var track in _audioTracks)
            {
                var item = new ToolStripMenuItem(track.Name);
                item.Click += (_, _) => _mediaPlayer.SetAudioTrack(track.Id);
                if (track.Id == currentAudioTrack)
                {
                    item.Checked = true;
                }
                menu.Items.Add(item);
            }
        }

        menu.Show(_audioButton, new Point(0, _audioButton.Height));
    }

    private static bool TryParseXmltvTime(string value, out DateTime utc)
    {
        utc = default;
        var input = value.Trim();
        if (input.Length < 14)
        {
            return false;
        }

        var timestamp = input[..14];
        string? zone = null;
        if (input.Length >= 19 && (input[15] == '+' || input[15] == '-'))
        {
            var rawZone = input.Substring(15, 5);
            zone = $"{rawZone[..3]}:{rawZone[3..]}";
        }

        if (zone is not null && DateTimeOffset.TryParseExact(
                $"{timestamp} {zone}",
                "yyyyMMddHHmmss zzz",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out var dto))
        {
            utc = dto.UtcDateTime;
            return true;
        }

        if (!DateTime.TryParseExact(
                timestamp,
                "yyyyMMddHHmmss",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal,
                out var parsed))
        {
            return false;
        }

        utc = DateTime.SpecifyKind(parsed, DateTimeKind.Utc);
        return true;
    }

    private bool IsPlaybackCallbackSuppressed() => _isClosing || _resettingApp || _suppressPlaybackEventsForRestart || IsDisposed;

    private void HandleUnexpectedPlaybackStopOrEnd()
    {
        if (IsPlaybackCallbackSuppressed())
        {
            return;
        }

        _playbackTimer.Stop();
        if (_stopRequestedByUser)
        {
            _stopRequestedByUser = false;
            return;
        }
        UpdateRecordingUi();
        UpdatePlaybackControlVisibility();
        UpdatePlayPauseButtonText();

        if (!ShouldAutoRestartLivePlayback())
        {
            if (_currentPlayingItem is not null)
            {
                _lastPlayableItem = _currentPlayingItem;
            }

            _currentPlayingItem = null;
            _livePlaybackBehindLiveEdge = false;
            _mutedForInstantPause = false;
            _isSeekableContent = false;
            _progressSlider.Visible = false;
            _progressLabel.Visible = false;
            _progressRow.Visible = false;
            _progressSlider.Value = 0;
            _progressLabel.Text = "00:00 / 00:00";
            ShowIdleScreenImageIfNeeded();
            UpdatePlaybackControlVisibility();
            UpdatePlayPauseButtonText();
            UpdateVlcButtonState();
            return;
        }

        _lastLiveAutoRestartUtc = DateTime.UtcNow;
        RestartCurrentLivePlayback();
    }

    private bool ShouldAutoRestartLivePlayback()
    {
        if (_isClosing
            || _mutedForInstantPause
            || IsVlcPlaybackActive()
            || _currentPlayingItem is null
            || string.IsNullOrWhiteSpace(_currentPlayingItem.Url)
            || _currentPlayingItem.ItemType is not PlaylistItemType.Live and not PlaylistItemType.Favorite)
        {
            return false;
        }

        var now = DateTime.UtcNow;
        if (now < _suppressLiveAutoRestartUntilUtc || now - _lastLiveAutoRestartUtc < TimeSpan.FromSeconds(3))
        {
            return false;
        }

        return true;
    }

    private void SuppressLiveAutoRestart()
    {
        _suppressLiveAutoRestartUntilUtc = DateTime.UtcNow.AddSeconds(4);
    }

    private async void TogglePlayPause()
    {
        if (_mediaPlayer.IsPlaying)
        {
            PausePlaybackImmediately();
            UpdatePlayPauseButtonText();
            EnsurePlaybackControlsVisible();
            return;
        }

        if (_currentPlayingItem is null)
        {
            if (_lastPlayableItem is null || string.IsNullOrWhiteSpace(_lastPlayableItem.Url))
            {
                return;
            }

            await PlayItemAsync(_lastPlayableItem);
            return;
        }

        CloseSportsStreamBrowser();
        HideStartupScreenImage();
        RestoreAudioBeforeResume();
        _mediaPlayer.SetPause(false);
        UpdatePlayPauseButtonText();
        EnsurePlaybackControlsVisible();
    }

    private void StopPlaybackFromButton()
    {
        StopPlaybackLikeStopButton(saveState: true);
    }

    private void StopPlaybackLikeStopButton(bool saveState)
    {
        if (_currentPlayingItem is not null)
        {
            _lastPlayableItem = _currentPlayingItem;
        }

        if (GetActiveRecordingCount() > 0)
        {
            StopAllActiveRecordings("Optagelse stoppet.");
        }

        _suppressPlaybackControlLayout = true;
        SuspendPlaybackControlRedraw();
        _playerControls.SuspendLayout();
        _playbackButtonsContainer.SuspendLayout();
        _playbackButtonsFlow.SuspendLayout();
        try
        {
            SuppressLiveAutoRestart();
            _stopRequestedByUser = true;
            _mediaPlayer.Pause();
            _mediaPlayer.Stop();
            _playbackTimer.Stop();
            _currentPlayingItem = null;
            _livePlaybackBehindLiveEdge = false;
            _mutedForInstantPause = false;
            _isSeekableContent = false;
            _progressSlider.Visible = false;
            _progressLabel.Visible = false;
            _progressRow.Visible = false;
            _progressSlider.Value = 0;
            _progressLabel.Text = "00:00 / 00:00";
            UpdateRecordingUi();
            UpdatePlaybackControlVisibility();
            UpdateVlcButtonState();
            UpdatePlayPauseButtonText();
            ShowStartupScreenImage();
            SetStatusLabelPlainText("Klar");
            _channelsList.Invalidate();
            _favoritesSimpleList.Invalidate();
            if (saveState)
            {
                SaveState();
            }
        }
        finally
        {
            _playbackButtonsFlow.ResumeLayout(performLayout: false);
            _playbackButtonsContainer.ResumeLayout(performLayout: false);
            _playerControls.ResumeLayout(performLayout: false);
            _suppressPlaybackControlLayout = false;
            EnsurePlaybackControlsVisible();
            ResumePlaybackControlRedraw();
        }
    }

    private void PausePlaybackImmediately()
    {
        if (IsCurrentLiveChannel())
        {
            _livePlaybackBehindLiveEdge = true;
        }

        _playbackTimer.Stop();
        _mutedForInstantPause = false;
        _mediaPlayer.SetPause(true);
    }

    private void RestoreAudioBeforeResume()
    {
        _mutedForInstantPause = false;
        ApplyVolumeState();
    }

    private void ReturnToLivePlayback()
    {
        if (!IsCurrentLiveChannel())
        {
            return;
        }

        RestartCurrentLivePlayback();
        ShowTemporaryStatus("Tilbage på LIVE", 3000);
    }




    private void ConfigurePlaybackHoverMenus()
    {
        _playbackHoverMenu.FormBorderStyle = FormBorderStyle.None;
        _playbackHoverMenu.ShowInTaskbar = false;
        _playbackHoverMenu.StartPosition = FormStartPosition.Manual;
        _playbackHoverMenu.TopMost = true;
        _playbackHoverMenu.Opacity = 0.5;
        _playbackHoverMenu.BackColor = Color.Black;
        _playbackHoverMenu.Padding = Padding.Empty;

        _playbackHoverMenuLabel.AutoSize = true;
        _playbackHoverMenuLabel.BackColor = Color.Black;
        _playbackHoverMenuLabel.ForeColor = Color.White;
        _playbackHoverMenuLabel.Font = new Font(Font.FontFamily, Font.Size, FontStyle.Bold);
        _playbackHoverMenuLabel.Padding = new Padding(10, 6, 10, 6);
        _playbackHoverMenuLabel.TextAlign = ContentAlignment.MiddleCenter;
        if (!_playbackHoverMenu.Controls.Contains(_playbackHoverMenuLabel))
        {
            _playbackHoverMenu.Controls.Add(_playbackHoverMenuLabel);
        }

        AttachPlaybackHoverMenu(_localPicturePreviousButton, () => L("Forrige", "Previous"));
        AttachPlaybackHoverMenu(_localPictureNextButton, () => L("Næste", "Next"));
        AttachPlaybackHoverMenu(_localPictureSlideshowButton, () => _localPictureSlideshowActive ? L("Stop slideshow", "Stop slideshow") : L("Slideshow", "Slideshow"));
        AttachPlaybackHoverMenu(_seeLiveButton, () => L("Se LIVE", "Watch LIVE"));
        AttachPlaybackHoverMenu(_playPauseButton, () => _localPictureSlideshowActive
            ? (_localPictureSlideshowPaused ? L("Afspil", "Play") : L("Pause", "Pause"))
            : (_mediaPlayer.IsPlaying ? L("Pause", "Pause") : L("Afspil", "Play")));
        AttachPlaybackHoverMenu(_stopPlaybackButton, () => L("Stop", "Stop"));
        AttachPlaybackHoverMenu(_muteButton, () => _isMuted ? L("Lydløs", "Mute") : L("Lyd til", "Sound on"));
        AttachPlaybackHoverMenu(_fullscreenButton, () => _fullscreenForm is null ? L("Fuld skærm", "Fullscreen") : L("Luk fuld skærm", "Exit fullscreen"));
        AttachPlaybackHoverMenu(_subtitleButton, () => L("Undertekster", "Subtitles"));
        AttachPlaybackHoverMenu(_audioButton, () => L("Lydspor", "Audio tracks"));
        AttachPlaybackHoverMenu(_castButton, () => L("Cast", "Cast"));
        AttachPlaybackHoverMenu(_recordButton, () => IsRecordButtonStopMode() ? L("Stop optagelse", "Stop recording") : L("Optag", "Record"));
        AttachPlaybackHoverMenu(_vlcButton, () => _vlcButton.AccessibleName ?? _vlcButton.Text);
    }

    private void AttachPlaybackHoverMenu(Control control, Func<string> textProvider)
    {
        _playbackHoverTextProviders[control] = textProvider;
        control.MouseEnter += (_, _) => ShowPlaybackHoverMenu(control, textProvider());
        control.MouseMove += (_, _) => ShowPlaybackHoverMenu(control, textProvider());
        control.MouseLeave += (_, _) => HidePlaybackHoverMenu();
        control.VisibleChanged += (_, _) => { if (!control.Visible) HidePlaybackHoverMenu(); };
        control.ParentChanged += (_, _) => RegisterPlaybackHoverParent(control.Parent);
        RegisterPlaybackHoverParent(control.Parent);
    }

    private void RegisterPlaybackHoverParent(Control? parent)
    {
        if (parent is null || !_playbackHoverParents.Add(parent))
        {
            return;
        }

        parent.MouseMove += HandlePlaybackHoverParentMouseMove;
        parent.MouseLeave += (_, _) => HidePlaybackHoverMenu();
    }

    private void HandlePlaybackHoverParentMouseMove(object? sender, MouseEventArgs e)
    {
        if (sender is not Control parent)
        {
            return;
        }

        foreach (var entry in _playbackHoverTextProviders)
        {
            var control = entry.Key;
            if (!ReferenceEquals(control.Parent, parent) || control.Enabled || !control.Visible || !control.Bounds.Contains(e.Location))
            {
                continue;
            }

            ShowPlaybackHoverMenu(control, entry.Value());
            return;
        }

        HidePlaybackHoverMenu();
    }

    private void ShowPlaybackHoverMenu(Control control, string text)
    {
        if (string.IsNullOrWhiteSpace(text) || !control.Visible)
        {
            HidePlaybackHoverMenu();
            return;
        }

        _playbackHoverMenuLabel.Text = text;
        var preferredSize = _playbackHoverMenuLabel.GetPreferredSize(Size.Empty);
        _playbackHoverMenu.ClientSize = preferredSize;
        _playbackHoverMenuLabel.Location = Point.Empty;
        _playbackHoverMenuLabel.Size = preferredSize;
        var screenLocation = control.PointToScreen(new Point((control.Width - preferredSize.Width) / 2, -preferredSize.Height - 8));
        _playbackHoverMenu.Location = screenLocation;
        if (!_playbackHoverMenu.Visible)
        {
            _playbackHoverMenu.Show(this);
        }
    }

    private void HidePlaybackHoverMenu()
    {
        if (_playbackHoverMenu.Visible)
        {
            _playbackHoverMenu.Hide();
        }
    }

    private void ConfigureFullscreenButton()
    {
        ConfigurePlaybackControlButton(_fullscreenButton);
        _fullscreenButton.MinimumSize = PlaybackIconButtonSize;
        _fullscreenButton.Width = PlaybackIconButtonSize.Width;
        _fullscreenButton.MaximumSize = PlaybackIconButtonSize;
        CenterButtonText(_fullscreenButton);
        ApplyFullscreenButtonVisualState();
    }

    private void ApplyStandardPlaybackButtonColors(Button button)
    {
        button.FlatAppearance.BorderColor = _darkMode ? DarkBorder : Color.Silver;
        button.FlatAppearance.MouseOverBackColor = _darkMode ? DarkAccentHover : SystemColors.ControlLight;
        button.FlatAppearance.MouseDownBackColor = _darkMode ? DarkAccent : SystemColors.ControlDark;
        button.BackColor = _darkMode ? DarkInput : SystemColors.ControlLight;
        button.ForeColor = button.Enabled
            ? _darkMode ? DarkText : SystemColors.ControlText
            : Color.FromArgb(96, 96, 96);
    }

    private void ApplyFullscreenButtonVisualState()
    {
        ApplyStandardPlaybackButtonColors(_fullscreenButton);
    }

    private static int GetPlaybackTextButtonWidth(Button button, string text)
    {
        var measured = TextRenderer.MeasureText(text, button.Font);
        return Math.Max(PlaybackControlButtonMinWidth, measured.Width + button.Padding.Horizontal + 20);
    }

    private static void ConfigurePlaybackControlButton(Button button)
    {
        button.AutoSize = false;
        button.Height = PlaybackIconButtonSize.Height;
        button.Padding = new Padding(8, 4, 8, 4);
        button.Margin = new Padding(0, 0, PlaybackControlButtonGap, 0);
        button.MinimumSize = PlaybackIconButtonSize;
        button.Width = PlaybackIconButtonSize.Width;
        button.MaximumSize = PlaybackIconButtonSize;
        button.Cursor = Cursors.Hand;
        button.TabStop = false;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 1;
        button.UseVisualStyleBackColor = false;
        CenterButtonText(button);
    }

    private void ConfigureRecordButton()
    {
        ConfigurePlaybackControlButton(_recordButton);
        CenterButtonText(_recordButton);
    }

    private void ConfigureRecordButtonContextMenu()
    {
        RegisterContextMenuTheme(_recordButtonContextMenu);
        _recordButtonContextMenu.Items.Clear();
        _recordButtonContextMenu.Items.Add(_recordButtonContextMenuItem);
        _recordButtonContextMenu.Opening += (_, e) =>
        {
            UpdateRecordButtonContextMenuText();
            _recordButtonContextMenuItem.Enabled = _recordButton.Enabled;
            e.Cancel = !_recordButton.Visible;
        };
        _recordButtonContextMenuItem.Click += async (_, _) => await ToggleLiveRecordingAsync();
        _recordButton.ContextMenuStrip = _recordButtonContextMenu;
        UpdateRecordButtonContextMenuText();
    }

    private bool IsRecordButtonStopMode()
    {
        return _recordButton.Text == L("Stop optagelse", "Stop recording")
            || _recordButton.Text == "Stop optagelse"
            || _recordButton.Text == "Stop recording";
    }

    private void UpdateRecordButtonContextMenuText()
    {
        _recordButtonContextMenuItem.Text = IsRecordButtonStopMode()
            ? L("Stop optagelse", "Stop recording")
            : L("Optag", "Record");
    }

    private void UpdateRecordButtonIcon()
    {
        var isStoppingRecording = IsRecordButtonStopMode();
        ApplyPlaybackButtonImage(_recordButton, isStoppingRecording ? StopRecordButtonImageFileName : RecordButtonImageFileName, isStoppingRecording ? L("Stop optagelse", "Stop recording") : L("Optag", "Record"));
    }

    private void ConfigureRecordingIndicator(bool showIndicator)
    {
        showIndicator = false;
        _recordButtonIndicatorLabel.AutoSize = true;
        _recordButtonIndicatorLabel.Text = "●";
        _recordButtonIndicatorLabel.Font = new Font(Font.FontFamily, Font.Size * 2f, FontStyle.Bold);
        _recordButtonIndicatorLabel.ForeColor = Color.Red;
        _recordButtonIndicatorLabel.BackColor = Color.Transparent;
        _recordButtonIndicatorLabel.TextAlign = ContentAlignment.MiddleCenter;
        _recordButtonIndicatorLabel.Padding = Padding.Empty;
        _recordButtonIndicatorLabel.Visible = showIndicator;
        var topMargin = Math.Max(0, (PlaybackIconButtonSize.Height - _recordButtonIndicatorLabel.GetPreferredSize(Size.Empty).Height) / 2);
        _recordButtonIndicatorLabel.Margin = new Padding(0, topMargin, PlaybackControlButtonGap, 0);
    }

    private void ConfigureTvGuideButton()
    {
        ConfigurePlaybackControlButton(_tvGuideButton);
        var image = GetButtonImage(TvGuideButtonImageFileName, SidebarIconScale);
        var targetSize = image?.Size ?? new Size(SidebarNavButtonHeight, SidebarNavButtonHeight);
        _tvGuideButton.MinimumSize = targetSize;
        _tvGuideButton.Size = targetSize;
        _tvGuideButton.MaximumSize = targetSize;
        _tvGuideButton.UseVisualStyleBackColor = false;
        _tvGuideButton.FlatStyle = FlatStyle.Flat;
        _tvGuideButton.Padding = Padding.Empty;
        _tvGuideButton.Margin = Padding.Empty;
        var transparentButtonBackColor = _tvGuideButton.Parent?.BackColor ?? _playbackButtonsContainer.BackColor;
        _tvGuideButton.FlatAppearance.BorderSize = 0;
        _tvGuideButton.FlatAppearance.BorderColor = transparentButtonBackColor;
        _tvGuideButton.FlatAppearance.MouseOverBackColor = transparentButtonBackColor;
        _tvGuideButton.FlatAppearance.MouseDownBackColor = transparentButtonBackColor;
        _tvGuideButton.BackColor = transparentButtonBackColor;
        _tvGuideButton.ForeColor = transparentButtonBackColor;
        _tvGuideButton.Image = image;
        _tvGuideButton.AccessibleName = "TV-Guide";
        _tvGuideButton.ImageAlign = ContentAlignment.MiddleCenter;
        _tvGuideButton.TextAlign = ContentAlignment.MiddleCenter;
        _tvGuideButton.TextImageRelation = TextImageRelation.Overlay;
        _tvGuideButton.AutoEllipsis = false;
        CenterButtonText(_tvGuideButton);
        _tvGuideButton.Text = string.Empty;
    }

    private void ApplyCastButtonVisualState()
    {
        ApplyPlaybackButtonImage(_castButton, CastButtonImageFileName, L("Cast", "Cast"));
        ApplyStandardPlaybackButtonColors(_castButton);
        ResizeCastButtonToCurrentText();
    }

    private void ResizeCastButtonToCurrentText()
    {
        _castButton.Width = PlaybackIconButtonSize.Width;
        _castButton.MinimumSize = PlaybackIconButtonSize;
        _castButton.MaximumSize = PlaybackIconButtonSize;
        CenterButtonText(_castButton);
        RecenterPlaybackButtons();
    }

    private void ConfigureMuteButton()
    {
        ConfigurePlaybackControlButton(_muteButton);
        _muteButton.Font = new Font(Font.FontFamily, Font.Size, FontStyle.Regular);
        _muteButton.AccessibleName = "Mute";
        _muteButton.UseVisualStyleBackColor = false;
        _muteButton.FlatStyle = FlatStyle.Flat;
        _muteButton.TextAlign = ContentAlignment.MiddleCenter;
        _muteButton.ImageAlign = ContentAlignment.MiddleCenter;
        _muteButton.TextImageRelation = TextImageRelation.Overlay;
        _muteButton.AutoEllipsis = false;
        UpdateMuteButtonIcon();
    }

    private void UpdateMuteButtonIcon()
    {
        ApplyPlaybackButtonImage(_muteButton, _isMuted ? MuteButtonImageFileName : SoundOnButtonImageFileName, _isMuted ? L("Lydløs", "Mute") : L("Lyd til", "Sound on"));
        ApplyMuteButtonVisualState();
    }

    private void ApplyMuteButtonVisualState()
    {
        ApplyStandardPlaybackButtonColors(_muteButton);
    }

    private void ToggleMuteFromButton()
    {
        if (!_isMuted)
        {
            if (_volumeSlider.Value > 0)
            {
                _lastNonZeroVolume = _volumeSlider.Value;
            }

            _isMuted = true;
            if (_volumeSlider.Value != 0)
            {
                _volumeSlider.Value = 0;
                UpdateVolumePercentLabel();
            }

            ApplyVolumeState();
            return;
        }

        _isMuted = false;
        if (_volumeSlider.Value == 0)
        {
            _volumeSlider.Value = Math.Max(1, Math.Min(VolumePercentMaximum, _lastNonZeroVolume));
            UpdateVolumePercentLabel();
        }

        ApplyVolumeState(unmuteWhenVolumeAboveZero: true);
    }

    private void ConfigureVlcButton()
    {
        ConfigurePlaybackControlButton(_vlcButton);
        if (_simpleMode)
        {
            _vlcButton.MinimumSize = Size.Empty;
            _vlcButton.MaximumSize = Size.Empty;
            _vlcButton.UseVisualStyleBackColor = false;
            _vlcButton.FlatStyle = FlatStyle.Flat;
            _vlcButton.FlatAppearance.BorderSize = 1;
            if (string.IsNullOrWhiteSpace(_vlcButton.Text))
            {
                _vlcButton.Text = L("Afspil i VLC", "Play in VLC");
            }

            _vlcButton.AccessibleName = _vlcButton.Text;
            _vlcButton.TextAlign = ContentAlignment.MiddleCenter;
            _vlcButton.AutoEllipsis = false;
            ApplySimpleModeTextButtonSize(_vlcButton);
            ApplyVlcButtonVisualState();
            return;
        }

        _vlcButton.MinimumSize = PlaybackIconButtonSize;
        _vlcButton.Width = PlaybackIconButtonSize.Width;
        _vlcButton.MaximumSize = PlaybackIconButtonSize;
        _vlcButton.UseVisualStyleBackColor = false;
        _vlcButton.FlatStyle = FlatStyle.Flat;
        if (string.IsNullOrWhiteSpace(_vlcButton.AccessibleName))
        {
            _vlcButton.AccessibleName = L("Afspil i VLC", "Play in VLC");
        }
        _vlcButton.TextAlign = ContentAlignment.MiddleCenter;
        _vlcButton.AutoEllipsis = false;
        ApplyVlcButtonVisualState();
    }

    private int GetReservedVlcButtonWidth()
    {
        return PlaybackIconButtonSize.Width;
    }

    private int GetVlcButtonWidth(string? text)
    {
        var measured = TextRenderer.MeasureText(string.IsNullOrWhiteSpace(text) ? L("Afspil i VLC", "Play in VLC") : text, _vlcButton.Font);
        return Math.Max(PlaybackControlButtonMinWidth, measured.Width + _vlcButton.Padding.Horizontal + 10);
    }

    private void UpdateVlcButtonState()
    {
        var isPlayingInVlc = IsVlcPlaybackActive();
        var vlcText = isPlayingInVlc ? L("Afspil i Stream", "Play in Stream") : L("Afspil i VLC", "Play in VLC");
        ApplyPlaybackButtonImage(_vlcButton, isPlayingInVlc ? StreamButtonImageFileName : VlcButtonImageFileName, vlcText);
        _vlcButton.Enabled = isPlayingInVlc || (_currentPlayingItem is not null && !string.IsNullOrWhiteSpace(_currentPlayingItem.Url));
        ConfigureVlcButton();
        CenterButtonText(_vlcButton);
        ApplyVlcButtonVisualState();
    }

    private void ApplyVlcButtonVisualState()
    {
        ApplyStandardPlaybackButtonColors(_vlcButton);
    }

    private bool IsVlcPlaybackActive()
    {
        return _vlcProcess is not null && !_vlcProcess.HasExited;
    }

    private async Task ToggleVlcPlaybackAsync()
    {
        if (IsVlcPlaybackActive())
        {
            var itemToResume = _vlcPlaybackItem ?? _currentPlayingItem;
            _suppressPlaybackControlLayout = true;
            SuspendPlaybackControlRedraw();
            _playerControls.SuspendLayout();
            _playbackButtonsContainer.SuspendLayout();
            try
            {
                StopVlcPlaybackProcess();
                ClearVlcPlaybackState();
                if (itemToResume is not null)
                {
                    await PlayItemAsync(itemToResume);
                }
            }
            finally
            {
                _playbackButtonsContainer.ResumeLayout(performLayout: true);
                _playerControls.ResumeLayout(performLayout: true);
                _suppressPlaybackControlLayout = false;
                EnsurePlaybackControlsVisible();
                ResumePlaybackControlRedraw();
            }
            return;
        }

        await PlayCurrentItemInVlcAsync();
    }

    private async Task PlayCurrentItemInVlcAsync()
    {
        if (_currentPlayingItem is null || string.IsNullOrWhiteSpace(_currentPlayingItem.Url))
        {
            ShowAppMessage("Der afspilles ikke noget, som kan åbnes i VLC.", "Afspil i VLC", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var vlcPath = FindVlcExecutablePath();
        if (vlcPath is null)
        {
            ShowAppMessage("VLC er ikke installeret på computeren.", "Afspil i VLC", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            var item = _currentPlayingItem;
            var startInfo = new ProcessStartInfo
            {
                FileName = vlcPath,
                UseShellExecute = false
            };
            startInfo.ArgumentList.Add(item.Url);
            var process = Process.Start(startInfo);
            if (process is null)
            {
                ShowAppMessage("VLC kunne ikke startes.", "Afspil i VLC", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            _vlcProcess = process;
            _vlcPlaybackItem = item;
            process.EnableRaisingEvents = true;
            process.Exited += (_, _) => BeginInvokeIfReady(async () => await HandleVlcProcessExitedAsync(process));

            SuppressLiveAutoRestart();
            _mediaPlayer.Pause();
            _mediaPlayer.Stop();
            UpdatePlayPauseButtonText();
            UpdateVlcButtonState();
            _statusLabel.Text = $"Afspiller i VLC: {item.Name}";
        }
        catch (Exception ex)
        {
            ClearVlcPlaybackState();
            ShowAppMessage($"VLC kunne ikke startes.\n\n{ex.Message}", "Afspil i VLC", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        await Task.CompletedTask;
    }

    private async Task HandleVlcProcessExitedAsync(Process process)
    {
        try
        {
            if (!ReferenceEquals(_vlcProcess, process))
            {
                return;
            }

            var itemToResume = _vlcPlaybackItem;
            _suppressPlaybackControlLayout = true;
            SuspendPlaybackControlRedraw();
            _playerControls.SuspendLayout();
            _playbackButtonsContainer.SuspendLayout();
            _vlcProcess = null;
            _vlcPlaybackItem = null;
            UpdateVlcButtonState();
            if (_isClosing || itemToResume is null)
            {
                RestorePlaybackStatus();
                return;
            }

            try
            {
                await PlayItemAsync(itemToResume);
            }
            catch (Exception ex)
            {
                RestorePlaybackStatus();
                ShowAppMessage($"Afspilning i appen kunne ikke genoptages efter VLC blev lukket.\n\n{ex.Message}", "Afspil i Stream", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        finally
        {
            _playbackButtonsContainer.ResumeLayout(performLayout: true);
            _playerControls.ResumeLayout(performLayout: true);
            _suppressPlaybackControlLayout = false;
            if (!_isClosing)
            {
                EnsurePlaybackControlsVisible();
            }
            ResumePlaybackControlRedraw();

            process.Dispose();
        }
    }

    private void ClearVlcPlaybackState()
    {
        _vlcProcess = null;
        _vlcPlaybackItem = null;
        UpdateVlcButtonState();
    }

    private void StopVlcPlaybackProcess()
    {
        var process = _vlcProcess;
        _vlcProcess = null;
        if (process is null)
        {
            return;
        }

        try
        {
            if (!process.HasExited)
            {
                if (process.CloseMainWindow())
                {
                    process.WaitForExit(1500);
                }

                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
        }
        catch
        {
            // Ignore failures when VLC is already closed or cannot be terminated.
        }
        finally
        {
            process.Dispose();
            UpdateVlcButtonState();
        }
    }

    private static string? FindVlcExecutablePath()
    {
        var candidates = new List<string>();
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        if (!string.IsNullOrWhiteSpace(programFiles))
        {
            candidates.Add(Path.Combine(programFiles, "VideoLAN", "VLC", "vlc.exe"));
        }

        if (!string.IsNullOrWhiteSpace(programFilesX86))
        {
            candidates.Add(Path.Combine(programFilesX86, "VideoLAN", "VLC", "vlc.exe"));
        }

        var path = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var directory in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            candidates.Add(Path.Combine(directory.Trim(), OperatingSystem.IsWindows() ? "vlc.exe" : "vlc"));
        }

        return candidates.FirstOrDefault(File.Exists);
    }

    private void ConfigureSeeLiveButton()
    {
        _seeLiveButton.AutoSize = false;
        _seeLiveButton.Height = PlaybackIconButtonSize.Height;
        _seeLiveButton.MinimumSize = PlaybackIconButtonSize;
        _seeLiveButton.Width = PlaybackIconButtonSize.Width;
        _seeLiveButton.MaximumSize = PlaybackIconButtonSize;
        _seeLiveButton.Padding = new Padding(8, 4, 8, 4);
        _seeLiveButton.Margin = new Padding(0, 0, PlaybackControlButtonGap, 0);
        _seeLiveButton.Cursor = Cursors.Hand;
        _seeLiveButton.TabStop = false;
        _seeLiveButton.UseVisualStyleBackColor = false;
        _seeLiveButton.FlatStyle = FlatStyle.Flat;
        _seeLiveButton.FlatAppearance.BorderColor = Color.White;
        _seeLiveButton.FlatAppearance.BorderSize = 1;
        _seeLiveButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(210, 0, 0);
        _seeLiveButton.FlatAppearance.MouseDownBackColor = Color.DarkRed;
        _seeLiveButton.BackColor = Color.Red;
        _seeLiveButton.ForeColor = Color.White;
        _seeLiveButton.Text = "LIVE";
        CenterButtonText(_seeLiveButton);
    }

    private void ConfigurePlaybackIconButton()
    {
        _playPauseButton.AutoSize = false;
        _playPauseButton.Size = PlaybackIconButtonSize;
        _playPauseButton.MinimumSize = PlaybackIconButtonSize;
        _playPauseButton.MaximumSize = PlaybackIconButtonSize;
        _playPauseButton.Padding = Padding.Empty;
        _playPauseButton.Margin = new Padding(0, 0, PlaybackControlButtonGap, 0);
        _playPauseButton.Cursor = Cursors.Hand;
        _playPauseButton.TabStop = false;
        _playPauseButton.TextAlign = ContentAlignment.MiddleCenter;
        _playPauseButton.ImageAlign = ContentAlignment.MiddleCenter;
        _playPauseButton.TextImageRelation = TextImageRelation.Overlay;
        _playPauseButton.AutoEllipsis = false;
    }

    private Image? GetButtonImage(string fileName, float scale = 1f, bool allowInSimpleMode = false)
    {
        if (_simpleMode && !allowInSimpleMode && !string.Equals(fileName, MenuButtonImageFileName, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var cacheKey = Math.Abs(scale - 1f) < 0.01f
            ? $"{fileName}:{allowInSimpleMode}"
            : $"{fileName}@{scale:0.##}:{allowInSimpleMode}";
        if (_buttonImages.TryGetValue(cacheKey, out var cachedImage))
        {
            return cachedImage;
        }

        var path = FindBundledAssetPath(fileName);
        if (string.IsNullOrWhiteSpace(path))
        {
            if (string.Equals(fileName, SidebarAddButtonImageFileName, StringComparison.OrdinalIgnoreCase))
            {
                var generated = CreatePlusButtonImage(scale);
                _buttonImages[cacheKey] = generated;
                return generated;
            }

            return null;
        }

        try
        {
            using var sourceImage = Image.FromFile(path);
            var baseImageSize = Math.Min(PlaybackIconButtonSize.Width - 18, PlaybackIconButtonSize.Height - 12);
            var imageSize = Math.Max(1, (int)Math.Round(baseImageSize * scale));
            var image = new Bitmap(sourceImage, new Size(imageSize, imageSize));
            _buttonImages[cacheKey] = image;
            return image;
        }
        catch
        {
            return null;
        }
    }

    private Image? GetCenteredButtonImage(string imageFileName, Size targetSize, int? verticalOffsetOverride = null, bool allowInSimpleMode = false)
    {
        var verticalOffset = verticalOffsetOverride ?? (string.Equals(imageFileName, PlayButtonImageFileName, StringComparison.OrdinalIgnoreCase) ? PlayIconVerticalOffset : 0);
        var cacheKey = $"centered:{imageFileName}:{targetSize.Width}x{targetSize.Height}:{verticalOffset}:{allowInSimpleMode}";
        if (_buttonImages.TryGetValue(cacheKey, out var cachedImage))
        {
            return cachedImage;
        }

        var image = GetButtonImage(imageFileName, allowInSimpleMode: allowInSimpleMode);
        if (image is null)
        {
            return null;
        }

        var centered = CreateCenteredButtonImage(image, targetSize, verticalOffset);
        _buttonImages[cacheKey] = centered;
        return centered;
    }

    private static Bitmap CreateCenteredButtonImage(Image image, Size targetSize, int verticalOffset = 0)
    {
        var canvas = new Bitmap(Math.Max(1, targetSize.Width), Math.Max(1, targetSize.Height));
        using var graphics = Graphics.FromImage(canvas);
        graphics.Clear(Color.Transparent);
        var sourceBounds = GetVisibleImageBounds(image);
        var x = Math.Max(0, (canvas.Width - sourceBounds.Width) / 2);
        var y = Math.Max(0, (canvas.Height - sourceBounds.Height) / 2) + verticalOffset;
        graphics.DrawImage(image, new Rectangle(x, y, sourceBounds.Width, sourceBounds.Height), sourceBounds, GraphicsUnit.Pixel);
        return canvas;
    }

    private static Rectangle GetVisibleImageBounds(Image image)
    {
        Bitmap? temporaryBitmap = null;
        var bitmap = image as Bitmap;
        if (bitmap is null)
        {
            temporaryBitmap = new Bitmap(image);
            bitmap = temporaryBitmap;
        }

        try
        {
            var minX = bitmap.Width;
            var minY = bitmap.Height;
            var maxX = -1;
            var maxY = -1;

            for (var y = 0; y < bitmap.Height; y++)
            {
                for (var x = 0; x < bitmap.Width; x++)
                {
                    if (bitmap.GetPixel(x, y).A <= 16)
                    {
                        continue;
                    }

                    minX = Math.Min(minX, x);
                    minY = Math.Min(minY, y);
                    maxX = Math.Max(maxX, x);
                    maxY = Math.Max(maxY, y);
                }
            }

            return maxX >= minX && maxY >= minY
                ? Rectangle.FromLTRB(minX, minY, maxX + 1, maxY + 1)
                : new Rectangle(0, 0, image.Width, image.Height);
        }
        finally
        {
            temporaryBitmap?.Dispose();
        }
    }

    private Image CreatePlusButtonImage(float scale)
    {
        var baseImageSize = Math.Min(PlaybackIconButtonSize.Width - 18, PlaybackIconButtonSize.Height - 12);
        var imageSize = Math.Max(1, (int)Math.Round(baseImageSize * scale));
        var image = new Bitmap(imageSize, imageSize);
        using var graphics = Graphics.FromImage(image);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.Transparent);
        using var pen = new Pen(Color.White, Math.Max(2f, imageSize / 7f))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        var center = imageSize / 2f;
        var inset = Math.Max(3f, imageSize * 0.22f);
        graphics.DrawLine(pen, center, inset, center, imageSize - inset);
        graphics.DrawLine(pen, inset, center, imageSize - inset, center);
        return image;
    }

    private void ApplyPlaybackButtonImage(Button button, string imageFileName, string accessibleText)
    {
        if (_simpleMode)
        {
            button.Image = null;
            button.AccessibleName = accessibleText;
            button.Text = accessibleText;
            button.TextAlign = ContentAlignment.MiddleCenter;
            button.TextImageRelation = TextImageRelation.Overlay;
            button.AutoEllipsis = false;
            ApplySimpleModeTextButtonSize(button);
            return;
        }

        var image = GetCenteredButtonImage(imageFileName, PlaybackIconButtonSize);
        button.Image = image;
        button.AccessibleName = accessibleText;
        button.Text = image is null ? accessibleText : string.Empty;
        button.ImageAlign = ContentAlignment.MiddleCenter;
        button.TextAlign = ContentAlignment.MiddleCenter;
        button.TextImageRelation = TextImageRelation.Overlay;
        button.AutoEllipsis = false;
        if (image is not null)
        {
            button.Padding = string.Equals(imageFileName, PlayButtonImageFileName, StringComparison.OrdinalIgnoreCase)
                ? new Padding(0, PlayIconVerticalOffset, 0, 0)
                : Padding.Empty;
            button.MinimumSize = PlaybackIconButtonSize;
            button.Size = PlaybackIconButtonSize;
            button.MaximumSize = PlaybackIconButtonSize;
        }
    }

    private void ApplySearchButtonImage(Button button, string imageFileName, string accessibleText)
    {
        var image = GetButtonImage(imageFileName);
        button.Image = image;
        button.AccessibleName = accessibleText;
        button.Text = image is null ? accessibleText : string.Empty;
        button.ImageAlign = ContentAlignment.MiddleCenter;
        button.TextAlign = ContentAlignment.MiddleCenter;
        button.TextImageRelation = TextImageRelation.Overlay;
        button.AutoEllipsis = false;
    }

    private void UpdatePlayPauseButtonText()
    {
        if (_localPictureSlideshowActive)
        {
            ApplyPlaybackButtonImage(_playPauseButton, _localPictureSlideshowPaused ? PlayButtonImageFileName : PauseButtonImageFileName, _localPictureSlideshowPaused ? L("Afspil", "Play") : L("Pause", "Pause"));
            _stopPlaybackButton.Enabled = _currentPlayingItem is not null || _mediaPlayer.IsPlaying;
            UpdateSeeLiveButtonVisibility();
            return;
        }

        var isPlaying = _mediaPlayer.IsPlaying && !_mutedForInstantPause;
        var playText = L("Afspil", "Play");
        var pauseText = L("Pause", "Pause");
        ApplyPlaybackButtonImage(
            _playPauseButton,
            isPlaying ? PauseButtonImageFileName : PlayButtonImageFileName,
            isPlaying ? pauseText : playText);
        _stopPlaybackButton.Enabled = _currentPlayingItem is not null || _mediaPlayer.IsPlaying;
        UpdateSeeLiveButtonVisibility();
    }


    private void SuspendPlaybackControlRedraw()
    {
        _playbackControlRedrawSuspendCount++;
        if (_playbackControlRedrawSuspendCount != 1)
        {
            return;
        }

        SetControlRedraw(_playerControls, enabled: false);
        SetControlRedraw(_playbackButtonsContainer, enabled: false);
        SetControlRedraw(_playbackButtonsFlow, enabled: false);
    }

    private void ResumePlaybackControlRedraw()
    {
        if (_playbackControlRedrawSuspendCount <= 0)
        {
            _playbackControlRedrawSuspendCount = 0;
            return;
        }

        _playbackControlRedrawSuspendCount--;
        if (_playbackControlRedrawSuspendCount != 0)
        {
            return;
        }

        SetControlRedraw(_playbackButtonsFlow, enabled: true);
        SetControlRedraw(_playbackButtonsContainer, enabled: true);
        SetControlRedraw(_playerControls, enabled: true);
        _playbackButtonsFlow.Invalidate();
        _playbackButtonsContainer.Invalidate();
        _playerControls.Invalidate();
    }

    private static void SetControlRedraw(Control control, bool enabled)
    {
        if (!control.IsHandleCreated)
        {
            return;
        }

        SendMessage(control.Handle, WmSetRedraw, enabled ? new IntPtr(1) : IntPtr.Zero, IntPtr.Zero);
    }

    private bool ShouldShowPlaybackControls() => true;

    private void HidePlaybackControlsWhenIdle()
    {
        RestorePlaybackControlVisibility();
        _playerControls.Visible = true;
    }

    private void RecenterPlaybackButtons()
    {
        if (_suppressPlaybackControlLayout)
        {
            return;
        }

        UpdateNormalVideoSurfaceBounds();

        if (!ShouldShowPlaybackControls())
        {
            HidePlaybackControlsWhenIdle();
            UpdateNormalVideoSurfaceBounds();
            return;
        }

        if (_fullscreenForm is not null && !_playerControls.Visible)
        {
            return;
        }

        SuspendPlaybackControlRedraw();
        UpdateTvGuideButtonVisibility();
        UpdateVlcButtonState();
        RestorePlaybackControlVisibility();
        ApplyLocalPictureControlMode();

        var containerWidth = Math.Max(1, _playbackButtonsContainer.ClientSize.Width);
        const bool useWrappedLayout = true;

        _playbackButtonsContainer.SuspendLayout();
        try
        {
            ConfigurePlaybackWrapMode(useWrappedLayout);
            ApplyLocalPictureControlMode();

            var leftReserved = 0;
            var rightReserved = 0;
            var availableCenterWidth = Math.Max(80, containerWidth - leftReserved - rightReserved - 8);
            _playbackButtonsFlow.MaximumSize = new Size(availableCenterWidth, 0);
            var preferredSize = _playbackButtonsFlow.GetPreferredSize(new Size(availableCenterWidth, 0));
            var progressHeight = _progressRow.Visible ? _progressRow.Height : 0;
            var targetHeight = Math.Max(_playerControls.MinimumSize.Height, _playerControls.Height > 0 ? _playerControls.Height : 96);
            var containerHeight = Math.Max(PlaybackIconButtonSize.Height + 8, targetHeight - progressHeight - PlaybackControlBottomSafePadding);
            var topPadding = Math.Max(0, ((containerHeight - preferredSize.Height) / 2) - (PlaybackControlBottomSafePadding / 2));
            var measuredControlsWidth = GetVisiblePlaybackFlowControlsWidth();
            if (measuredControlsWidth <= 0)
            {
                measuredControlsWidth = GetPlaybackFlowControlsWidth(includeHidden: true);
            }

            var visibleControlsWidth = Math.Min(availableCenterWidth, measuredControlsWidth);
            var leftPadding = Math.Max(0, (availableCenterWidth - visibleControlsWidth) / 2);
            var targetPadding = new Padding(leftPadding, topPadding, 0, 0);
            var targetBounds = new Rectangle(leftReserved, 0, availableCenterWidth, containerHeight);
            if (_playbackButtonsFlow.Padding != targetPadding)
            {
                _playbackButtonsFlow.Padding = targetPadding;
            }

            if (_playbackButtonsFlow.Bounds != targetBounds)
            {
                _playbackButtonsFlow.Bounds = targetBounds;
            }

            UpdateNormalVideoSurfaceBounds();
            PositionPlaybackTvGuideButton(topPadding);
        }
        finally
        {
            _playbackButtonsContainer.ResumeLayout(performLayout: true);
            ResumePlaybackControlRedraw();
        }

        _playbackButtonsContainer.PerformLayout();
        _playbackButtonsFlow.PerformLayout();
        UpdateNormalVideoSurfaceBounds();
    }

    private void ApplyCompactPlaybackControlSizing(int containerWidth)
    {
        var buttons = new[]
        {
            _seeLiveButton, _playPauseButton, _stopPlaybackButton, _muteButton, _subtitleButton, _audioButton,
            _fullscreenButton, _castButton, _recordButton, _vlcButton
        };
        var naturalWidths = buttons.ToDictionary(button => button, GetNaturalPlaybackButtonWidth);
        var totalNaturalWidth = naturalWidths.Sum(pair => pair.Value + pair.Key.Margin.Horizontal) + _volumeSlider.Width + 80;
        var scale = totalNaturalWidth <= containerWidth
            ? 1.0
            : Math.Max(0.62, Math.Min(1.0, containerWidth / (double)Math.Max(1, totalNaturalWidth)));

        foreach (var button in buttons)
        {
            var compactWidth = Math.Max(44, (int)Math.Round(naturalWidths[button] * scale));
            if (ReferenceEquals(button, _castButton) && !string.IsNullOrWhiteSpace(_activeRendererName))
            {
                compactWidth = Math.Max(compactWidth, naturalWidths[button]);
            }

            if (button.Width != compactWidth)
            {
                button.Width = compactWidth;
                button.MinimumSize = new Size(compactWidth, PlaybackIconButtonSize.Height);
                button.MaximumSize = new Size(compactWidth, PlaybackIconButtonSize.Height);
            }
        }
    }

    private int GetNaturalPlaybackButtonWidth(Button button)
    {
        return PlaybackIconButtonSize.Width;
    }

    private int GetVisiblePlaybackFlowControlsWidth() => GetPlaybackFlowControlsWidth(includeHidden: false);

    private void PositionPlaybackTvGuideButton(int topPadding)
    {
        var targetSize = _tvGuideButton.Size.Width > 0 && _tvGuideButton.Size.Height > 0
            ? _tvGuideButton.Size
            : new Size(SidebarNavButtonHeight, SidebarNavButtonHeight);
        var videoLeft = _videoSurfacePanel.Left;
        if (_videoSurfacePanel.IsHandleCreated && _playbackButtonsContainer.IsHandleCreated)
        {
            videoLeft = _playbackButtonsContainer.PointToClient(_videoSurfacePanel.PointToScreen(Point.Empty)).X;
        }

        var left = Math.Max(0, Math.Min(videoLeft, Math.Max(0, _playbackButtonsContainer.ClientSize.Width - targetSize.Width)));
        var controlCenterY = topPadding + (PlaybackIconButtonSize.Height / 2);
        var top = Math.Max(0, controlCenterY - (targetSize.Height / 2));
        var targetBounds = new Rectangle(left, top, targetSize.Width, targetSize.Height);
        if (_tvGuideButton.Bounds != targetBounds)
        {
            _tvGuideButton.Bounds = targetBounds;
        }

        _tvGuideButton.BringToFront();
    }

    private int GetPlaybackFlowControlsWidth(bool includeHidden)
    {
        var width = 0;
        foreach (Control control in _playbackButtonsFlow.Controls)
        {
            if (!includeHidden && !control.Visible)
            {
                continue;
            }

            if (includeHidden
                && (ReferenceEquals(control, _localPicturePreviousButton)
                    || ReferenceEquals(control, _localPictureNextButton)
                    || ReferenceEquals(control, _localPictureSlideshowButton)
                    || ReferenceEquals(control, _seeLiveButton)
                    || ReferenceEquals(control, _recordButtonIndicatorLabel)))
            {
                continue;
            }

            var preferred = control.GetPreferredSize(Size.Empty);
            width += Math.Max(control.Width, preferred.Width) + control.Margin.Horizontal;
        }

        return width;
    }

    private int GetRightPlaybackButtonsReservedWidth()
    {
        var indicatorWidth = _recordButtonIndicatorLabel.Visible ? _recordButtonIndicatorLabel.Width + _recordButtonIndicatorLabel.Margin.Horizontal : 0;
        return _castButton.Width + _castButton.Margin.Horizontal
            + _vlcButton.Width + _vlcButton.Margin.Horizontal
            + _recordButton.Width + _recordButton.Margin.Horizontal
            + indicatorWidth
            + 16;
    }

    private int GetPlaybackButtonAlignedTop(int flowTopPadding)
    {
        return Math.Max(0, flowTopPadding + _playPauseButton.Margin.Top);
    }

    private void PositionRightPlaybackButtons(int containerWidth, int buttonTop)
    {
        var x = Math.Max(8, containerWidth - 8 - _recordButton.Width);
        var y = buttonTop;
        SetControlLocationIfChanged(_recordButton, new Point(x, y));

        if (_recordButtonIndicatorLabel.Visible)
        {
            x -= _recordButtonIndicatorLabel.Width + _recordButtonIndicatorLabel.Margin.Horizontal;
            SetControlLocationIfChanged(_recordButtonIndicatorLabel, new Point(Math.Max(8, x), Math.Max(0, buttonTop + ((PlaybackIconButtonSize.Height - _recordButtonIndicatorLabel.Height) / 2))));
        }

        x -= _vlcButton.Width + _vlcButton.Margin.Horizontal;
        SetControlLocationIfChanged(_vlcButton, new Point(Math.Max(8, x), y));

        x -= _castButton.Width + _castButton.Margin.Horizontal;
        SetControlLocationIfChanged(_castButton, new Point(Math.Max(8, x), y));

    }

    private static void SetControlLocationIfChanged(Control control, Point location)
    {
        if (control.Location != location)
        {
            control.Location = location;
        }
    }

    private void ConfigurePlaybackWrapMode(bool useWrappedLayout)
    {
        if (useWrappedLayout)
        {
            MoveRightPlaybackButtonsToFlow();
            ApplyPlaybackFlowControlOrder();
            return;
        }

        MoveRightPlaybackButtonsToContainer();
    }

    private void ApplyPlaybackFlowControlOrder()
    {
        var orderedControls = new Control[]
        {
            _localPicturePreviousButton,
            _localPictureNextButton,
            _localPictureSlideshowButton,
            _seeLiveButton,
            _playPauseButton,
            _stopPlaybackButton,
            _muteButton,
            _volumePanel,
            _fullscreenButton,
            _subtitleButton,
            _audioButton,
            _castButton,
            _vlcButton,
            _recordButton,
            _recordButtonIndicatorLabel
        };

        for (var index = 0; index < orderedControls.Length; index++)
        {
            if (ReferenceEquals(orderedControls[index].Parent, _playbackButtonsFlow))
            {
                _playbackButtonsFlow.Controls.SetChildIndex(orderedControls[index], index);
            }
        }
    }

    private void MoveRightPlaybackButtonsToFlow()
    {
        MoveControlToPlaybackFlow(_castButton);
        MoveControlToPlaybackFlow(_vlcButton);
        MoveControlToPlaybackFlow(_recordButton);
        MoveControlToPlaybackFlow(_recordButtonIndicatorLabel);
    }

    private void MoveRightPlaybackButtonsToContainer()
    {
        MoveControlToPlaybackFlow(_fullscreenButton);
        MoveControlToPlaybackContainer(_castButton);
        MoveControlToPlaybackContainer(_vlcButton);
        MoveControlToPlaybackContainer(_recordButton);
        MoveControlToPlaybackContainer(_recordButtonIndicatorLabel);
        _castButton.BringToFront();
        _vlcButton.BringToFront();
        _recordButton.BringToFront();
        _recordButtonIndicatorLabel.BringToFront();
    }

    private void MoveControlToPlaybackFlow(Control control)
    {
        if (ReferenceEquals(control.Parent, _playbackButtonsFlow))
        {
            return;
        }

        control.Parent?.Controls.Remove(control);
        _playbackButtonsFlow.Controls.Add(control);
    }

    private void MoveControlToPlaybackContainer(Control control)
    {
        if (ReferenceEquals(control.Parent, _playbackButtonsContainer))
        {
            return;
        }

        control.Parent?.Controls.Remove(control);
        _playbackButtonsContainer.Controls.Add(control);
    }



    private bool IsLocalPictureModeActive()
    {
        return _localPictureViewer.Image is not null;
    }

    private void ApplyLocalPictureControlMode()
    {
        var pictureMode = IsLocalPictureModeActive();
        _localPicturePreviousButton.Visible = pictureMode;
        _localPictureNextButton.Visible = pictureMode;
        _localPictureSlideshowButton.Visible = pictureMode;
        if (!pictureMode)
        {
            return;
        }


        if (_fullscreenForm is null || _playerControls.Visible)
        {
            _playerControls.Visible = true;
        }
        _progressRow.Visible = false;
        _playPauseButton.Visible = _localPictureSlideshowActive;
        _stopPlaybackButton.Visible = false;
        _muteButton.Visible = false;
        _volumePanel.Visible = false;
        _subtitleButton.Visible = false;
        _audioButton.Visible = false;
        _recordButton.Visible = false;
        _recordButtonIndicatorLabel.Visible = false;
        _vlcButton.Visible = false;
        _tvGuideButton.Visible = false;
        _seeLiveButton.Visible = false;
        MoveControlToPlaybackFlow(_castButton);
        MoveControlToPlaybackFlow(_fullscreenButton);
        _castButton.Visible = true;
        _fullscreenButton.Visible = true;
        if (_playbackButtonsFlow.Controls.Contains(_castButton)
            && _playbackButtonsFlow.Controls.Contains(_localPicturePreviousButton)
            && _playbackButtonsFlow.Controls.Contains(_localPictureNextButton)
            && _playbackButtonsFlow.Controls.Contains(_fullscreenButton)
            && _playbackButtonsFlow.Controls.Contains(_localPictureSlideshowButton))
        {
            _playbackButtonsFlow.Controls.SetChildIndex(_localPicturePreviousButton, 0);
            _playbackButtonsFlow.Controls.SetChildIndex(_localPictureNextButton, 1);
            _playbackButtonsFlow.Controls.SetChildIndex(_fullscreenButton, 2);
            _playbackButtonsFlow.Controls.SetChildIndex(_localPictureSlideshowButton, 3);
            _playbackButtonsFlow.Controls.SetChildIndex(_castButton, 4);
            if (_localPictureSlideshowActive && _playbackButtonsFlow.Controls.Contains(_playPauseButton))
            {
                _playbackButtonsFlow.Controls.SetChildIndex(_playPauseButton, 5);
            }
        }
        ApplyPlaybackButtonImage(_localPicturePreviousButton, PreviousPictureButtonImageFileName, L("Forrige", "Previous"));
        ApplyPlaybackButtonImage(_localPictureNextButton, NextPictureButtonImageFileName, L("Næste", "Next"));
        ApplyPlaybackButtonImage(_castButton, CastButtonImageFileName, L("Cast", "Cast"));
        ApplyPlaybackButtonImage(_localPictureSlideshowButton,
            _localPictureSlideshowActive ? StopSlideshowButtonImageFileName : SlideshowButtonImageFileName,
            _localPictureSlideshowActive ? L("Stop slideshow", "Stop slideshow") : L("Slideshow", "Slideshow"));
        if (_localPictureSlideshowActive)
        {
            ApplyPlaybackButtonImage(_playPauseButton, _localPictureSlideshowPaused ? PlayButtonImageFileName : PauseButtonImageFileName, _localPictureSlideshowPaused ? L("Afspil", "Play") : L("Pause", "Pause"));
        }

        var localPictureFullscreenActive = _fullscreenForm is not null && ReferenceEquals(_fullscreenSurfaceControl, _localPictureViewer);
        ApplyPlaybackButtonImage(_fullscreenButton,
            localPictureFullscreenActive ? ExitFullscreenButtonImageFileName : FullscreenButtonImageFileName,
            localPictureFullscreenActive ? L("Luk fuld skærm", "Exit fullscreen") : L("Fuld skærm", "Fullscreen"));
        UpdateLocalPictureNavigationButtons();
    }

    private void RestorePlaybackControlVisibility()
    {
        _playerControls.Visible = true;
        _playbackButtonsContainer.Visible = true;
        _playbackButtonsFlow.Visible = true;
        _playPauseButton.Visible = true;
        _stopPlaybackButton.Visible = true;
        _fullscreenButton.Visible = true;
        _castButton.Visible = true;
        _muteButton.Visible = true;
        _subtitleButton.Visible = true;
        _audioButton.Visible = true;
        _recordButton.Visible = true;
        foreach (Control child in _playerControls.Controls)
        {
            child.Visible = true;
        }

        foreach (Control child in _playbackButtonsFlow.Controls)
        {
            if (!ReferenceEquals(child, _seeLiveButton)
                && !ReferenceEquals(child, _localPicturePreviousButton)
                && !ReferenceEquals(child, _localPictureNextButton)
                && !ReferenceEquals(child, _localPictureSlideshowButton)
                && !ReferenceEquals(child, _recordButtonIndicatorLabel))
            {
                child.Visible = true;
            }
        }

        ApplySimpleModePlaybackControlVisibility();
    }

    private void ApplySimpleModePlaybackControlVisibility()
    {
        if (!_simpleMode)
        {
            return;
        }

        _tvGuideButton.Visible = false;
        _stopPlaybackButton.Visible = false;
        _recordButton.Visible = false;
        _recordButtonIndicatorLabel.Visible = false;
    }

    private void EnsurePlaybackControlsVisible()
    {
        if (_suppressPlaybackControlLayout)
        {
            return;
        }

        if (_fullscreenForm is null && !ReferenceEquals(_playerControls.Parent, _videoHost))
        {
            _playerControls.Parent?.Controls.Remove(_playerControls);
            _videoHost.Controls.Add(_playerControls);
            _playerControls.Dock = DockStyle.Bottom;
        }

        if (!ShouldShowPlaybackControls())
        {
            HidePlaybackControlsWhenIdle();
            UpdateNormalVideoSurfaceBounds();
            return;
        }

        if (_fullscreenForm is not null && !_playerControls.Visible)
        {
            return;
        }

        RestorePlaybackControlVisibility();
        ApplyLocalPictureControlMode();
        _playerControls.BringToFront();
        RecenterPlaybackButtons();
        if (_fullscreenForm is not null)
        {
            return;
        }

        if (!_screenImageBox.Visible && !_castImageBox.Visible && !_sportsBrowserPanel.Visible)
        {
            _videoSurfacePanel.SendToBack();
        }
        UpdateNormalVideoSurfaceBounds();
    }

    private void UpdateTvGuideButtonVisibility()
    {
        if (_simpleMode)
        {
            _tvGuideButton.Visible = false;
            _sidebarSportStreamButton.Visible = false;
            _sidebarTvGuideSearchButton.Visible = false;
            _sidebarTvGuideButton.Visible = false;
            return;
        }

        _tvGuideButton.Visible = _fullscreenForm is null && WindowState == FormWindowState.Maximized && ShouldShowPlaybackControls();
        _tvGuideButton.Enabled = true;
        _sidebarSportStreamButton.Visible = !_hiddenSidebarUtilityButtons.Contains(SidebarUtilitySportId);
        _sidebarTvGuideSearchButton.Visible = !_hiddenSidebarUtilityButtons.Contains(SidebarUtilitySearchId);
        _sidebarTvGuideButton.Visible = !_hiddenSidebarUtilityButtons.Contains(SidebarUtilityTvGuideId);
    }

    private void UpdateSeeLiveButtonVisibility()
    {
        _seeLiveButton.Visible = IsCurrentLiveChannel() && _livePlaybackBehindLiveEdge;
    }

    private bool IsCurrentLiveChannel()
    {
        return _currentPlayingItem?.ItemType is PlaylistItemType.Live or PlaylistItemType.Favorite;
    }

    private void PositionSportsBrowserCloseButton()
    {
        _sportsBrowserCloseButton.Location = new Point(
            Math.Max(0, _sportsBrowserPanel.Width - _sportsBrowserCloseButton.Width - 28),
            8);
    }

    private async Task CompactSportsBrowserPageAsync()
    {
        if (_sportsBrowser.CoreWebView2 is null)
        {
            return;
        }

        const string script = """
            (() => {
                const style = document.getElementById('streetstream-compact-sports-style') || document.createElement('style');
                style.id = 'streetstream-compact-sports-style';
                style.textContent = `
                    html, body { margin-top: 0 !important; padding-top: 0 !important; }
                    body { zoom: .92; }
                    header, main, section, article { margin-top: 4px !important; margin-bottom: 6px !important; }
                    .container, .wrapper, .content, [class*=container], [class*=wrapper] { padding-top: 4px !important; padding-bottom: 4px !important; }
                    [class*=ad], [id*=ad], [class*=banner] { margin-top: 4px !important; margin-bottom: 4px !important; }
                `;
                if (!style.parentElement) document.head.appendChild(style);
            })();
            """;
        try
        {
            await _sportsBrowser.ExecuteScriptAsync(script);
        }
        catch
        {
            // Ignore pages that reject style injection.
        }
    }

    private async Task ShowSportsStreamBrowserAsync()
    {
        _sportsBrowserPanel.Visible = true;
        _sportsBrowserPanel.BringToFront();
        _sportsBrowserCloseButton.BringToFront();
        _videoSurfacePanel.BringToFront();
        _statusLabel.BringToFront();
        _downloadProgressRow.BringToFront();
        EnsurePlaybackControlsVisible();

        var target = new Uri("https://www.tvsporten.dk/");
        try
        {
            var userDataFolder = GetSportsBrowserUserDataFolder();
            Directory.CreateDirectory(userDataFolder);
            var environment = await CoreWebView2Environment.CreateAsync(userDataFolder: userDataFolder);
            await _sportsBrowser.EnsureCoreWebView2Async(environment);
            if (_sportsBrowser.CoreWebView2 is not null)
            {
                var current = string.IsNullOrWhiteSpace(_sportsBrowser.Source?.AbsoluteUri) ? null : _sportsBrowser.Source;
                if (current is null || !IsAllowedSportsStreamUri(current))
                {
                    _sportsBrowser.CoreWebView2.Navigate(target.AbsoluteUri);
                }
            }
        }
        catch (Exception ex)
        {
            _sportsBrowserPanel.Visible = false;
            ShowAppMessage($"Sport-stream kunne ikke åbnes.\n\n{ex.Message}", "Find sport-stream", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static string GetSportsBrowserUserDataFolder()
    {
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Stream",
            "WebView2");
    }

    private void CloseSportsStreamBrowser()
    {
        if (!_sportsBrowserPanel.Visible)
        {
            return;
        }

        _sportsBrowser.CoreWebView2?.Stop();
        _sportsBrowserPanel.Visible = false;
        if (ShouldShowIdleScreenImage())
        {
            ShowStartupScreenImage();
        }
        else if (!_screenImageBox.Visible && !_castImageBox.Visible)
        {
            _videoView.BringToFront();
        }
    }

    private void HandleSportsBrowserNavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri) || !IsAllowedSportsStreamUri(uri))
        {
            e.Cancel = true;
        }
    }

    private void HandleSportsBrowserNewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        e.Handled = true;
        if (Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri) && IsAllowedSportsStreamUri(uri))
        {
            _sportsBrowser.CoreWebView2?.Navigate(uri.AbsoluteUri);
        }
    }

    private static bool IsAllowedSportsStreamUri(Uri uri)
    {
        return uri.Scheme is "https" or "http"
            && (string.Equals(uri.Host, "tvsporten.dk", StringComparison.OrdinalIgnoreCase)
                || string.Equals(uri.Host, "www.tvsporten.dk", StringComparison.OrdinalIgnoreCase));
    }

    private bool ShouldShowIdleScreenImage()
    {
        return _currentPlayingItem is null
            && !_mediaPlayer.IsPlaying
            && string.IsNullOrWhiteSpace(_activeRendererName)
            && !_castImageBox.Visible
            && !_localPictureViewer.Visible
            && _localPictureViewer.Image is null
            && !_sportsBrowserPanel.Visible;
    }

    private void ShowIdleScreenImageIfNeeded()
    {
        if (ShouldShowIdleScreenImage())
        {
            ShowStartupScreenImage();
        }
    }

    private void ShowStartupScreenImage()
    {
        if (_simpleMode || !_showLogoScreen)
        {
            _screenImageBox.Visible = false;
            _videoView.BringToFront();
            EnsurePlaybackControlsVisible();
            return;
        }

        if (_screenImageBox.Image is null)
        {
            var screenPath = GetBundledImagePath("screen.png", "Screen.png");
            if (!string.IsNullOrWhiteSpace(screenPath))
            {
                using var image = Image.FromFile(screenPath);
                _screenImageBox.Image = new Bitmap(image);
            }
        }

        _screenImageBox.Visible = true;
        _screenImageBox.BringToFront();
        _videoSurfacePanel.BringToFront();
        _statusLabel.BringToFront();
        _downloadProgressRow.BringToFront();
        EnsurePlaybackControlsVisible();
    }

    private void HideStartupScreenImage()
    {
        _screenImageBox.Visible = false;
        if (!_castImageBox.Visible)
        {
            _videoView.BringToFront();
        }
    }

    private void ShowCastImage()
    {
        if (_simpleMode)
        {
            _screenImageBox.Visible = false;
            _castImageBox.Visible = false;
            _videoView.BringToFront();
            EnsurePlaybackControlsVisible();
            return;
        }

        if (_castImageBox.Image is null)
        {
            var castPath = GetBundledImagePath("cast.png", "Cast.png", CastButtonImageFileName);
            if (!string.IsNullOrWhiteSpace(castPath))
            {
                using var image = Image.FromFile(castPath);
                _castImageBox.Image = new Bitmap(image);
            }
        }

        _screenImageBox.Visible = false;
        _castImageBox.Visible = true;
        _castImageBox.BringToFront();
        _videoSurfacePanel.BringToFront();
        _statusLabel.BringToFront();
        _downloadProgressRow.BringToFront();
        EnsurePlaybackControlsVisible();
    }

    private void HideCastImage()
    {
        _castImageBox.Visible = false;
        if (_localPictureViewer.Visible)
        {
            _localPictureViewer.BringToFront();
        }
        else if (ShouldShowIdleScreenImage())
        {
            ShowStartupScreenImage();
        }
        else if (!_screenImageBox.Visible)
        {
            _videoView.BringToFront();
        }
    }

    private static string? GetBundledImagePath(params string[] fileNames)
    {
        foreach (var basePath in new[] { AppContext.BaseDirectory, AppDomain.CurrentDomain.BaseDirectory })
        {
            foreach (var fileName in fileNames)
            {
                var path = Path.Combine(basePath, fileName);
                if (File.Exists(path))
                {
                    return path;
                }
            }
        }

        return null;
    }

    private void ConfigureVideoFitMode()
    {
        _mediaPlayer.AspectRatio = null;
        _mediaPlayer.Scale = 0;
    }

    private static void SetTrackBarValueFromMousePosition(DotSlider slider, int mouseX)
    {
        slider.SetValueFromX(mouseX);
    }

    private void UpdateVolumePercentLabel()
    {
        _volumePercentLabel.Text = $"{_volumeSlider.Value}%";
    }

    private void ApplyVolumeSliderChange(bool unmuteWhenVolumeAboveZero = false)
    {
        UpdateVolumePercentLabel();
        ApplyVolumeState(unmuteWhenVolumeAboveZero);
    }

    private static int MapVolumePercentToPlayerVolume(int volumePercent)
    {
        var clampedPercent = Math.Max(VolumePercentMinimum, Math.Min(VolumePercentMaximum, volumePercent));
        if (clampedPercent == 0)
        {
            return 0;
        }

        var normalized = clampedPercent / (double)VolumePercentMaximum;
        return Math.Max(1, (int)Math.Round(normalized * MediaPlayerVolumeMaximum));
    }

    private static int MapPlayerVolumeToVolumePercent(int playerVolume)
    {
        var clampedVolume = Math.Max(0, Math.Min(MediaPlayerVolumeMaximum, playerVolume));
        if (clampedVolume == 0)
        {
            return 0;
        }

        var normalized = clampedVolume / (double)MediaPlayerVolumeMaximum;
        return Math.Max(1, (int)Math.Round(normalized * VolumePercentMaximum));
    }

    private void ApplyVolumeState(bool unmuteWhenVolumeAboveZero = false)
    {
        if (_volumeSlider.Value == 0)
        {
            _isMuted = true;
        }
        else
        {
            _lastNonZeroVolume = _volumeSlider.Value;
            if (unmuteWhenVolumeAboveZero)
            {
                _isMuted = false;
            }
        }

        _mediaPlayer.Volume = MapVolumePercentToPlayerVolume(_volumeSlider.Value);
        _mediaPlayer.Mute = _isMuted;
        UpdateMuteButtonIcon();
    }

    private void SetupRendererDiscovery()
    {
        void SyncRendererCache(Action update)
        {
            if (IsDisposed)
            {
                return;
            }

            if (IsHandleCreated)
            {
                BeginInvoke(update);
                return;
            }

            update();
        }

        foreach (var discovererName in new[] { "microdns_renderer", "chromecast" })
        {
            try
            {
                var discoverer = new RendererDiscoverer(_libVlc, discovererName);
                discoverer.ItemAdded += (_, item) => SyncRendererCache(() =>
                {
                    var renderer = item.RendererItem;
                    if (renderer is null)
                    {
                        return;
                    }

                    _renderers[renderer.Name] = renderer;
                });
                discoverer.ItemDeleted += (_, item) => SyncRendererCache(() =>
                {
                    var renderer = item.RendererItem;
                    if (renderer is null)
                    {
                        return;
                    }

                    _renderers.Remove(renderer.Name);
                });
                discoverer.Start();
                _rendererDiscoverers.Add(discoverer);
            }
            catch
            {
                // Renderer discovery modules vary by environment.
            }
        }
    }



    private void ShowLocalPictureCastMenu()
    {
        RefreshLocalPictureCastDevices();
        var menu = CreateContextMenuStrip();
        if (!string.IsNullOrWhiteSpace(_activeRendererName))
        {
            var stopCastingItem = menu.Items.Add("Stop casting", null, async (_, _) => await StopCastingAsync());
            stopCastingItem.Font = new Font(menu.Font, FontStyle.Bold);
            menu.Items.Add(new ToolStripSeparator());
        }

        if (string.IsNullOrWhiteSpace(_currentLocalPicturePath) || !File.Exists(_currentLocalPicturePath))
        {
            menu.Items.Add(L("Vælg et billede først", "Choose a picture first"), null, (_, _) => { }).Enabled = false;
        }
        else if (_renderers.Count == 0 && _localPictureCastDevices.Count == 0)
        {
            menu.Items.Add("Ingen casting-enheder fundet", null, (_, _) => { }).Enabled = false;
        }
        else
        {
            foreach (var pair in _localPictureCastDevices.OrderBy(x => x.Key))
            {
                menu.Items.Add(pair.Key, null, (_, _) => StartLocalPictureCasting(pair.Key, renderer: null, googleCastDevice: pair.Value));
            }

            foreach (var pair in _renderers
                .Where(x => !_localPictureCastDevices.ContainsKey(x.Key))
                .OrderBy(x => x.Key))
            {
                menu.Items.Add(pair.Key, null, (_, _) => StartLocalPictureCasting(pair.Key, pair.Value, googleCastDevice: null));
            }
        }

        ApplyContextMenuTheme(menu);
        menu.Show(_castButton, new Point(0, _castButton.Height));
    }

    private void RefreshLocalPictureCastDevices()
    {
        try
        {
            foreach (var device in GoogleCastPictureSender.DiscoverDevices(TimeSpan.FromMilliseconds(900)))
            {
                _localPictureCastDevices[device.Name] = device;
            }
        }
        catch
        {
            // Discovery is best-effort; keep the LibVLC renderer list as fallback.
        }
    }

    private void StartLocalPictureCasting(string rendererName, RendererItem? renderer, GoogleCastDevice? googleCastDevice)
    {
        _activeRendererName = rendererName;
        _localPictureGoogleCastSender?.Dispose();
        _localPictureGoogleCastSender = null;

        if (googleCastDevice is not null)
        {
            try
            {
                CastCurrentLocalPictureWithGoogleCast(googleCastDevice);
            }
            catch (Exception ex)
            {
                _localPictureGoogleCastSender?.Dispose();
                _localPictureGoogleCastSender = null;
                _statusLabel.Text = $"Casting af billede fejlede: {ex.Message}";
                return;
            }
        }
        else if (renderer is not null)
        {
            _mediaPlayer.SetRenderer(renderer);
            CastCurrentLocalPictureIfActive();
        }

        ShowCastImage();
        ApplyCastButtonVisualState();
        _statusLabel.Text = $"Caster billede til: {rendererName}";
    }

    private void CastCurrentLocalPictureWithGoogleCast(GoogleCastDevice device)
    {
        if (string.IsNullOrWhiteSpace(_currentLocalPicturePath) || !File.Exists(_currentLocalPicturePath))
        {
            return;
        }

        var castVideoPath = PrepareLocalPictureCastVideo(_currentLocalPicturePath);
        var castUri = EnsureLocalPictureCastServer(castVideoPath);
        _localPictureGoogleCastSender = new GoogleCastPictureSender(device);
        _localPictureGoogleCastSender.CastImageAsync(castUri, Path.GetFileName(_currentLocalPicturePath), GetCastContentType(castVideoPath)).GetAwaiter().GetResult();
    }

    private void CastCurrentLocalPictureIfActive()
    {
        if (_localPictureGoogleCastSender is not null)
        {
            if (!string.IsNullOrWhiteSpace(_currentLocalPicturePath) && File.Exists(_currentLocalPicturePath))
            {
                try
                {
                    var castVideoPath = PrepareLocalPictureCastVideo(_currentLocalPicturePath);
                    var castUri = EnsureLocalPictureCastServer(castVideoPath);
                    _localPictureGoogleCastSender.CastImageAsync(castUri, Path.GetFileName(_currentLocalPicturePath), GetCastContentType(castVideoPath)).GetAwaiter().GetResult();
                    _statusLabel.Text = $"Caster billede til: {_activeRendererName}";
                }
                catch (Exception ex)
                {
                    _statusLabel.Text = $"Casting af billede fejlede: {ex.Message}";
                }
            }

            return;
        }

        if (string.IsNullOrWhiteSpace(_activeRendererName)
            || string.IsNullOrWhiteSpace(_currentLocalPicturePath)
            || !File.Exists(_currentLocalPicturePath)
            || _renderers.TryGetValue(_activeRendererName, out var renderer) == false)
        {
            return;
        }

        try
        {
            _mediaPlayer.SetRenderer(renderer);
            _localPictureCastMedia?.Dispose();
            var castVideoPath = PrepareLocalPictureCastVideo(_currentLocalPicturePath);
            var castUri = EnsureLocalPictureCastServer(castVideoPath);
            _localPictureCastMedia = new Media(_libVlc, new Uri(castUri));
            _localPictureCastMedia.AddOption(":network-caching=1000");
            _localPictureCastMedia.AddOption(":no-audio");
            _mediaPlayer.Play(_localPictureCastMedia);
            _statusLabel.Text = $"Caster billede til: {_activeRendererName}";
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"Casting af billede fejlede: {ex.Message}";
        }
    }

    private string PrepareLocalPictureCastVideo(string picturePath)
    {
        var ffmpegPath = FindFfmpegExecutablePath();
        if (string.IsNullOrWhiteSpace(ffmpegPath))
        {
            throw new InvalidOperationException("ffmpeg blev ikke fundet. Billed-casting som video kræver ffmpeg.exe ved siden af appen eller i PATH.");
        }

        var outputDirectory = Path.Combine(Path.GetTempPath(), "Stream", "PictureCast");
        Directory.CreateDirectory(outputDirectory);
        var outputPath = Path.Combine(outputDirectory, $"picture-cast-{Guid.NewGuid():N}.mp4");
        var startInfo = new ProcessStartInfo
        {
            FileName = ffmpegPath,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };
        startInfo.ArgumentList.Add("-y");
        startInfo.ArgumentList.Add("-loop");
        startInfo.ArgumentList.Add("1");
        startInfo.ArgumentList.Add("-i");
        startInfo.ArgumentList.Add(picturePath);
        startInfo.ArgumentList.Add("-t");
        startInfo.ArgumentList.Add("600");
        startInfo.ArgumentList.Add("-r");
        startInfo.ArgumentList.Add("1");
        startInfo.ArgumentList.Add("-vf");
        startInfo.ArgumentList.Add("scale=trunc(iw/2)*2:trunc(ih/2)*2,format=yuv420p");
        startInfo.ArgumentList.Add("-c:v");
        startInfo.ArgumentList.Add("libx264");
        startInfo.ArgumentList.Add("-preset");
        startInfo.ArgumentList.Add("ultrafast");
        startInfo.ArgumentList.Add("-movflags");
        startInfo.ArgumentList.Add("+faststart");
        startInfo.ArgumentList.Add(outputPath);

        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("ffmpeg kunne ikke startes.");
        var stderrTask = process.StandardError.ReadToEndAsync();
        var stdoutTask = process.StandardOutput.ReadToEndAsync();
        process.WaitForExit(30000);
        if (!process.HasExited)
        {
            try { process.Kill(entireProcessTree: true); } catch { }
            throw new TimeoutException("ffmpeg nåede ikke at klargøre billedet til casting.");
        }

        _ = stdoutTask.GetAwaiter().GetResult();
        var stderr = stderrTask.GetAwaiter().GetResult();
        if (process.ExitCode != 0 || !File.Exists(outputPath))
        {
            throw new InvalidOperationException($"ffmpeg kunne ikke lave billedet om til video. {stderr}".Trim());
        }

        DeleteLocalPictureCastVideo();
        _localPictureCastVideoPath = outputPath;
        return outputPath;
    }

    private static string? FindFfmpegExecutablePath()
    {
        var executableName = OperatingSystem.IsWindows() ? "ffmpeg.exe" : "ffmpeg";
        foreach (var basePath in new[] { AppContext.BaseDirectory, AppDomain.CurrentDomain.BaseDirectory })
        {
            var candidate = Path.Combine(basePath, executableName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        var pathEnvironment = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var path in pathEnvironment.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = Path.Combine(path.Trim(), executableName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private void DeleteLocalPictureCastVideo()
    {
        if (string.IsNullOrWhiteSpace(_localPictureCastVideoPath))
        {
            return;
        }

        try
        {
            if (File.Exists(_localPictureCastVideoPath))
            {
                File.Delete(_localPictureCastVideoPath);
            }
        }
        catch
        {
            // Temporary cast files are best-effort cleanup.
        }
        finally
        {
            _localPictureCastVideoPath = null;
        }
    }

    private string EnsureLocalPictureCastServer(string picturePath)
    {
        lock (_localPictureCastServerLock)
        {
            _localPictureCastServerPath = picturePath;
            if (_localPictureCastServer is not null && _localPictureCastServerCts is not null)
            {
                return BuildLocalPictureCastUrl();
            }

            _localPictureCastServerCts = new CancellationTokenSource();
            _localPictureCastServer = new TcpListener(IPAddress.Any, 0);
            _localPictureCastServer.Start();
            _localPictureCastServerPort = ((IPEndPoint)_localPictureCastServer.LocalEndpoint).Port;
            _ = RunLocalPictureCastServerAsync(_localPictureCastServer, _localPictureCastServerCts.Token);
            return BuildLocalPictureCastUrl();
        }
    }

    private string BuildLocalPictureCastUrl()
    {
        string extension;
        lock (_localPictureCastServerLock)
        {
            extension = Path.GetExtension(_localPictureCastServerPath ?? string.Empty).ToLowerInvariant();
        }

        extension = extension is ".jpg" or ".jpeg" or ".png" or ".gif" or ".bmp" or ".webp" or ".mp4"
            ? extension
            : ".jpg";
        return $"http://{GetLocalNetworkAddressForCasting()}:{_localPictureCastServerPort}/picture{extension}?v={DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";
    }

    private static string GetLocalNetworkAddressForCasting()
    {
        foreach (var networkInterface in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (networkInterface.OperationalStatus != OperationalStatus.Up
                || networkInterface.NetworkInterfaceType == NetworkInterfaceType.Loopback
                || networkInterface.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
            {
                continue;
            }

            var properties = networkInterface.GetIPProperties();
            if (!properties.GatewayAddresses.Any(x => x.Address.AddressFamily == AddressFamily.InterNetwork))
            {
                continue;
            }

            var address = properties.UnicastAddresses
                .Select(x => x.Address)
                .FirstOrDefault(x => x.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(x));
            if (address is not null)
            {
                return address.ToString();
            }
        }

        return Dns.GetHostEntry(Dns.GetHostName()).AddressList
            .FirstOrDefault(x => x.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(x))
            ?.ToString() ?? IPAddress.Loopback.ToString();
    }

    private async Task RunLocalPictureCastServerAsync(TcpListener listener, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            TcpClient? client = null;
            try
            {
                client = await listener.AcceptTcpClientAsync(cancellationToken);
                _ = ServeLocalPictureCastClientAsync(client, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                client?.Dispose();
                break;
            }
            catch (ObjectDisposedException)
            {
                client?.Dispose();
                break;
            }
            catch
            {
                client?.Dispose();
            }
        }
    }

    private async Task ServeLocalPictureCastClientAsync(TcpClient client, CancellationToken cancellationToken)
    {
        using (client)
        {
            var stream = client.GetStream();
            await ReadLocalPictureCastRequestAsync(stream, cancellationToken);

            string? picturePath;
            lock (_localPictureCastServerLock)
            {
                picturePath = _localPictureCastServerPath;
            }

            if (string.IsNullOrWhiteSpace(picturePath) || !File.Exists(picturePath))
            {
                await WriteLocalPictureCastResponseAsync(stream, "404 Not Found", "text/plain", Encoding.UTF8.GetBytes("Not found"), cancellationToken);
                return;
            }

            var bytes = await File.ReadAllBytesAsync(picturePath, cancellationToken);
            await WriteLocalPictureCastResponseAsync(stream, "200 OK", GetCastContentType(picturePath), bytes, cancellationToken);
        }
    }

    private static async Task ReadLocalPictureCastRequestAsync(NetworkStream stream, CancellationToken cancellationToken)
    {
        var buffer = new byte[1024];
        var request = new StringBuilder();
        do
        {
            var bytesRead = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
            if (bytesRead <= 0)
            {
                break;
            }

            request.Append(Encoding.ASCII.GetString(buffer, 0, bytesRead));
        }
        while (!request.ToString().Contains("\r\n\r\n", StringComparison.Ordinal));
    }

    private static async Task WriteLocalPictureCastResponseAsync(NetworkStream stream, string status, string contentType, byte[] body, CancellationToken cancellationToken)
    {
        var header = Encoding.ASCII.GetBytes(
            $"HTTP/1.1 {status}\r\nContent-Type: {contentType}\r\nContent-Length: {body.Length}\r\nCache-Control: no-store\r\nAccess-Control-Allow-Origin: *\r\nConnection: close\r\n\r\n");
        await stream.WriteAsync(header.AsMemory(0, header.Length), cancellationToken);
        await stream.WriteAsync(body.AsMemory(0, body.Length), cancellationToken);
    }

    private static string GetImageContentType(string path)
    {
        return Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".bmp" => "image/bmp",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        };
    }

    private static string GetCastContentType(string path)
    {
        return Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".mp4" => "video/mp4",
            _ => GetImageContentType(path)
        };
    }

    private void StopLocalPictureCastServer()
    {
        lock (_localPictureCastServerLock)
        {
            _localPictureCastServerPath = null;
            _localPictureCastServerPort = 0;
            _localPictureCastServerCts?.Cancel();
            _localPictureCastServer?.Stop();
            _localPictureCastServer = null;
            _localPictureCastServerCts?.Dispose();
            _localPictureCastServerCts = null;
        }
    }

    private void ShowCastMenu()
    {
        if (IsLocalPictureModeActive())
        {
            ShowLocalPictureCastMenu();
            return;
        }

        var menu = CreateContextMenuStrip();

        if (!string.IsNullOrWhiteSpace(_activeRendererName))
        {
            var stopCastingItem = menu.Items.Add("Stop casting", null, async (_, _) => await StopCastingAsync());
            stopCastingItem.Font = new Font(menu.Font, FontStyle.Bold);
            menu.Items.Add(new ToolStripSeparator());
        }

        if (_renderers.Count == 0)
        {
            menu.Items.Add("Ingen casting-enheder fundet", null, (_, _) => { }).Enabled = false;
        }
        else
        {
            foreach (var pair in _renderers.OrderBy(x => x.Key))
            {
                menu.Items.Add(pair.Key, null, (_, _) =>
                {
                    _mediaPlayer.SetRenderer(pair.Value);
                    _activeRendererName = pair.Key;
                    ApplyVolumeState(unmuteWhenVolumeAboveZero: true);
                    ShowCastImage();
                    ApplyCastButtonVisualState();
                    _statusLabel.Text = $"Caster til: {pair.Key}";
                });
            }
        }

        ApplyContextMenuTheme(menu);
        menu.Show(_castButton, new Point(0, _castButton.Height));
    }

    private async Task StopCastingAsync()
    {
        var rendererName = _activeRendererName;

        // Stop and detach immediately when the Cast button is pressed; the delayed calls below are only safety retries.
        _mediaPlayer.Pause();
        _mediaPlayer.Stop();
        _mediaPlayer.SetRenderer(null);
        _localPictureCastMedia?.Dispose();
        _localPictureCastMedia = null;
        try
        {
            _localPictureGoogleCastSender?.StopAsync().GetAwaiter().GetResult();
        }
        catch
        {
            // The Chromecast connection may already be gone; stopping casting must never crash the app.
        }
        finally
        {
            _localPictureGoogleCastSender?.Dispose();
            _localPictureGoogleCastSender = null;
        }
        StopLocalPictureCastServer();
        DeleteLocalPictureCastVideo();

        _activeRendererName = null;
        HideCastImage();
        _castButton.Text = "Cast";
        _castButton.AccessibleName = "Cast";
        ApplyCastButtonVisualState();
        _playbackTimer.Stop();
        UpdatePlayPauseButtonText();
        _statusLabel.Text = string.IsNullOrWhiteSpace(rendererName)
            ? "Cast stoppet og Chromecast-forbindelse afbrudt."
            : $"Cast stoppet på {rendererName}, og Chromecast-forbindelse afbrudt.";

        await Task.Delay(120);
        _mediaPlayer.SetRenderer(null);
        _mediaPlayer.Stop();
        await Task.Delay(240);
        _mediaPlayer.SetRenderer(null);
        _mediaPlayer.Stop();

        if (!string.IsNullOrWhiteSpace(rendererName) && _currentPlayingItem is not null && !string.IsNullOrWhiteSpace(_currentPlayingItem.Url))
        {
            await Task.Delay(300);
            await ResumeLocalPlaybackFromCurrentItemAsync(rendererName);
        }
    }

    private Task ResumeLocalPlaybackFromCurrentItemAsync(string rendererName)
    {
        try
        {
            using var media = CreatePlaybackMedia(_currentPlayingItem!.Url, _currentPlayingItem.Name);
            _mediaPlayer.Play(media);
            _statusLabel.Text = $"Casting stoppet på {rendererName}. Afspiller nu lokalt i appen.";
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"Casting stoppet, men lokal afspilning fejlede: {ex.Message}";
        }

        return Task.CompletedTask;
    }

    private void ApplySidebarHiddenState()
    {
        var hideListPane = WindowState != FormWindowState.Maximized;
        _layout.Panel2Collapsed = false;
        _layout.Panel1Collapsed = hideListPane;
    }

    private void ApplySidebarNavState()
    {
        _sidebarNavExpanded = true;
        if (_simpleTabs || !_simpleMode || !IsSimpleModeNavigationLayoutReady())
        {
            LayoutMainNavigationButtons();
        }
        var showSidebarNav = !_hideTabsShowFavoritesOnly;
        _sidebarNav.Visible = showSidebarNav;
        if (_tabHost.RowStyles.Count > 0)
        {
            _tabHost.RowStyles[0].Height = showSidebarNav
                ? GetNavigationRowHeight()
                : 0;
        }

        _toggleSidebarButton.Checked = false;
        _tabHost.PerformLayout();
        ApplySearchBarResponsiveVisibility();
    }

    private int GetNavigationRowHeight()
    {
        if (_simpleTabs)
        {
            var rowCount = _tabs.SelectedTab?.Text == "Favoritter" ? 3 : 2;
            return GetSimpleModeTabRowHeight() * rowCount;
        }

        return _simpleMode ? GetSimpleModeTabRowHeight() * 2 : SidebarNavButtonHeight;
    }

    private bool IsSimpleModeNavigationLayoutReady()
    {
        return _sidebarNav.RowCount == 2
            && _sidebarNav.ColumnCount == 3
            && _sidebarNav.Controls.Contains(_channelsTabButton)
            && _sidebarNav.Controls.Contains(_moviesTabButton)
            && _sidebarNav.Controls.Contains(_seriesTabButton)
            && _sidebarNav.Controls.Contains(_favoritesTabButton);
    }

    private void ApplyHeaderMenuButtonImage()
    {
        var showMenu = WindowState == FormWindowState.Maximized;
        if (_simpleMode)
        {
            var menuImage = showMenu ? GetButtonImage(MenuButtonImageFileName) : null;
            _headerMenuButton.Image = menuImage;
            _headerMenuButton.Text = menuImage is null && showMenu ? "☰" : string.Empty;
            _headerMenuButton.Font = Font;
            _headerMenuButton.AccessibleName = showMenu ? L("Indstillinger", "Settings") : string.Empty;
            _headerMenuButton.ImageAlign = ContentAlignment.MiddleCenter;
            _headerMenuButton.TextAlign = ContentAlignment.MiddleCenter;
            _headerMenuButton.Visible = showMenu;
            return;
        }

        var image = GetButtonImage(showMenu ? MenuButtonImageFileName : MaximizeMenuImageFileName);
        _headerMenuButton.Image = image;
        _headerMenuButton.Text = image is null ? (showMenu ? "☰" : L("Maksimer", "Maximize")) : string.Empty;
        _headerMenuButton.Font = Font;
        _headerMenuButton.AccessibleName = showMenu ? L("Indstillinger", "Settings") : L("Maksimer vindue", "Maximize window");
        _headerMenuButton.ImageAlign = ContentAlignment.MiddleCenter;
        _headerMenuButton.TextAlign = ContentAlignment.MiddleCenter;
    }

    private void ApplySearchBarResponsiveVisibility()
    {
        var showSearchControls = WindowState == FormWindowState.Maximized;
        _searchLabel.Visible = false;
        _frontSearchBoxHost.Visible = showSearchControls;
        _frontSearchBox.Visible = showSearchControls;
        _clearSearchButton.Visible = false;
        UpdateClearSearchIconVisibility();
        ApplyHeaderMenuButtonImage();
        _headerMenuButton.Width = _simpleMode
            ? HeaderMenuIconButtonSize
            : showSearchControls ? HeaderMenuIconButtonSize : PlaybackIconButtonSize.Height;
        var menuColumnWidth = _simpleMode && showSearchControls
            ? SearchMenuColumnWidth
            : showSearchControls ? SearchMenuColumnWidth : SearchExpandButtonColumnWidth;
        _headerMenuButton.Height = showSearchControls ? HeaderMenuIconButtonSize : PlaybackIconButtonSize.Height;
        _headerMenuButton.Margin = showSearchControls
            ? new Padding(GetHeaderMenuButtonLeftMargin(_headerMenuButton.Width), 12, 0, 2)
            : new Padding(GetHeaderMenuButtonLeftMargin(PlaybackIconButtonSize.Height), 10, 0, 0);
        _headerMenuButton.BackColor = _darkMode ? DarkSurface : Color.Black;
        PositionHeaderImageButtons();
        _settingsMenu.ToolTipText = showSearchControls ? L("Indstillinger", "Settings") : L("Maksimer vindue", "Maximize window");
        if (_simpleMode)
        {
            _settingsMenu.ToolTipText = L("Indstillinger", "Settings");
        }
        UpdateRestoreWindowImageButtonVisibility();

        if (_searchBar is TableLayoutPanel searchLayout && searchLayout.ColumnStyles.Count >= 5)
        {
            searchLayout.ColumnStyles[0].Width = menuColumnWidth;
            searchLayout.ColumnStyles[1].Width = showSearchControls ? SearchLabelColumnWidth : 0;
            searchLayout.ColumnStyles[2].Width = showSearchControls ? GetSearchBoxColumnWidth(searchLayout.Padding, menuColumnWidth) : 0;
            searchLayout.ColumnStyles[3].Width = 0;
            searchLayout.ColumnStyles[4].SizeType = SizeType.Percent;
            searchLayout.ColumnStyles[4].Width = 100;
            searchLayout.PerformLayout();
        }

        PositionAppLogo();
        ApplyFooterResponsiveVisibility();
    }

    private void ApplyFooterResponsiveVisibility()
    {
        var showFooter = WindowState == FormWindowState.Maximized;
        _footerPanel.Visible = showFooter;
        _developerLabel.Visible = showFooter;
        if (_rootLayout.RowStyles.Count > 2)
        {
            _rootLayout.RowStyles[2].Height = showFooter ? 24 : 0;
        }
    }

    private int GetSearchBoxColumnWidth(Padding searchPadding, int menuColumnWidth = SearchMenuColumnWidth)
    {
        var targetRightEdge = Math.Max(0, GetFixedListPanelWidth());
        return Math.Max(0, targetRightEdge - SearchClearButtonRightAlignmentInset - searchPadding.Left - menuColumnWidth - SearchLabelColumnWidth - SearchClearButtonColumnWidth);
    }

    private int GetTabListRightEdge()
    {
        var visibleTabWidths = new[]
            {
                _mainTabsRow.Width,
                _favoritesTabButton.Width,
                _favoritesSubTabsRow.Width,
                _tabs.Width
            }
            .Where(width => width > 0)
            .ToList();

        if (visibleTabWidths.Count > 0)
        {
            return visibleTabWidths.Min();
        }

        return _tabHost.Width > 0 ? _tabHost.Width : GetFixedListPanelWidth();
    }

    private void MaximizeFromHeaderButton()
    {
        WindowState = FormWindowState.Maximized;
        ApplySidebarHiddenState();
        ApplySearchBarResponsiveVisibility();
        EnsureVideoPanelFullyVisible();
    }

    private void ChooseRecordingFolder()
    {
        try
        {
            var selectedPath = Directory.Exists(_recordingsFolderPath)
                ? _recordingsFolderPath
                : Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);

            using var dialog = new FolderBrowserDialog
            {
                Description = "Vælg mappe til optagelser og downloads",
                SelectedPath = selectedPath,
                ShowNewFolderButton = true,
                AutoUpgradeEnabled = false
            };

            if (dialog.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.SelectedPath))
            {
                return;
            }

            _recordingsFolderPath = dialog.SelectedPath;
            UpdateRecordingFolderMenuText();
            SaveState();
            _statusLabel.Text = $"Mappe til optagelser og downloads: {_recordingsFolderPath}";
        }
        catch (Exception ex)
        {
            ShowAppMessage($"Mappen til optagelser og downloads kunne ikke vælges.\n\n{ex.Message}", "Optagelse og download", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ApplyPlaceholderAndCreditColor()
    {
        _frontSearchPlaceholderLabel.ForeColor = _placeholderAndCreditText;
        ApplyDeveloperCreditTextColor();
        _frontSearchPlaceholderLabel.Invalidate();
        _developerLabel.Invalidate();
    }

    private void ApplyDeveloperCreditTextColor()
    {
        _developerLabel.ForeColor = Color.Gray;
    }

    private void ChooseStartupSplashImage()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "Billeder|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp",
            Title = "Vælg billede til loadingskærm"
        };

        if (dialog.ShowDialog() != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.FileName))
        {
            return;
        }

        _startupSplashImagePath = dialog.FileName;
        UpdateStartupSplashModeChecks();
        SaveState();
        _statusLabel.Text = "Billede til loadingskærm gemt.";
    }


    private void ChooseAppIconImage()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "Ikonfiler|*.ico",
            Title = "Vælg app-ikon (.ico)",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.FileName))
        {
            return;
        }

        try
        {
            var iconBytes = File.ReadAllBytes(dialog.FileName);
            using var stream = new MemoryStream(iconBytes);
            using var _ = new Icon(stream);
            _appIconIcoBase64 = Convert.ToBase64String(iconBytes);
            ApplyAppIcon();
            SaveState();
            _statusLabel.Text = "App-ikon gemt.";
        }
        catch (Exception ex)
        {
            ShowAppMessage($"App-ikonet kunne ikke indlæses. Vælg en gyldig .ico-fil.\n\n{ex.Message}", "App-ikon", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ChooseAppLogoImage()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "Billeder|*.png;*.jpg;*.jpeg;*.bmp;*.gif",
            Title = "Vælg app-banner",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.FileName))
        {
            return;
        }

        try
        {
            using var source = Image.FromFile(dialog.FileName);
            using var logo = new Bitmap(source);
            using var stream = new MemoryStream();
            logo.Save(stream, ImageFormat.Png);
            _appLogoPngBase64 = Convert.ToBase64String(stream.ToArray());
            ApplyAppLogo();
            SaveState();
            _statusLabel.Text = "App-banner gemt.";
        }
        catch (Exception ex)
        {
            ShowAppMessage($"App-banneret kunne ikke indlæses. Vælg en gyldig billedfil.\n\n{ex.Message}", "App-banner", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ApplyAppLogo()
    {
        DisposeAppLogoImage();
        var bytes = TryDecodeBase64(_appLogoPngBase64);
        if (bytes is null || bytes.Length == 0)
        {
            _appLogoBox.Image = null;
            _appLogoBox.Visible = false;
            return;
        }

        try
        {
            using var stream = new MemoryStream(bytes);
            using var image = Image.FromStream(stream);
            _appLogoImage = new Bitmap(image);
            _appLogoBox.Image = _appLogoImage;
            ApplyAppLogoVisibility();
        }
        catch
        {
            _appLogoPngBase64 = null;
            _appLogoBox.Image = null;
            _appLogoBox.Visible = false;
        }
    }

    private void ApplyAppLogoVisibility()
    {
        _appLogoBox.Visible = _showAppBanner && _appLogoBox.Image is not null;
        PositionAppLogo();
    }

    private void DisposeAppLogoImage()
    {
        if (_appLogoImage is null)
        {
            return;
        }

        if (ReferenceEquals(_appLogoBox.Image, _appLogoImage))
        {
            _appLogoBox.Image = null;
        }

        _appLogoImage.Dispose();
        _appLogoImage = null;
    }

    private void ApplyDefaultAppIcon()
    {
        var bundledIconBase64 = TryReadAssetAsBase64(DefaultAppIconFileName);
        if (!string.IsNullOrWhiteSpace(bundledIconBase64))
        {
            _appIconIcoBase64 = bundledIconBase64;
            ApplyAppIcon();
            return;
        }

        try
        {
            var executableIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if (executableIcon is not null)
            {
                DisposeAppIcon();
                _appIcon = executableIcon;
                Icon = _appIcon;
                ShowIcon = true;
                UpdateNotificationIconIcon();
            }
        }
        catch
        {
            // Keep the default WinForms icon if neither ikon.ico nor the executable icon can be loaded.
        }
    }

    private void ApplyAppIcon()
    {
        DisposeAppIcon();
        var bytes = TryDecodeBase64(_appIconIcoBase64);
        if (bytes is null || bytes.Length == 0)
        {
            ShowIcon = false;
            UpdateNotificationIconIcon();
            return;
        }

        try
        {
            using var stream = new MemoryStream(bytes);
            _appIcon = new Icon(stream);
            Icon = _appIcon;
            ShowIcon = true;
            UpdateNotificationIconIcon();
        }
        catch
        {
            _appIconIcoBase64 = null;
            ShowIcon = false;
            UpdateNotificationIconIcon();
        }
    }

    private void DisposeAppIcon()
    {
        if (_appIcon is null)
        {
            return;
        }

        if (ReferenceEquals(Icon, _appIcon))
        {
            Icon = null;
        }

        _appIcon.Dispose();
        _appIcon = null;
    }

    private void UseDefaultStartupSplash()
    {
        _startupSplashImagePath = null;
        UpdateStartupSplashModeChecks();
        SaveState();
        _statusLabel.Text = "Standard loadingskærm valgt.";
    }

    private void UpdateStartupSplashModeChecks()
    {
        _startupSplashEnabledButton.Checked = _showStartupSplash;
        var useDefaultSplash = string.IsNullOrWhiteSpace(_startupSplashImagePath) || !File.Exists(_startupSplashImagePath);
        _startupSplashUseDefaultButton.Checked = useDefaultSplash;
        _startupSplashImageButton.Checked = !useDefaultSplash;
    }

    private static readonly IReadOnlyDictionary<string, string> EnglishUiTranslations = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Streamingtjeneste"] = "Streaming service",
        ["Tilføj streamingtjeneste"] = "Add streaming service",
        ["Redigér streamingtjeneste"] = "Edit streaming service",
        ["Opdatér streamingtjeneste"] = "Update streaming service",
        ["Opdatér streamingtjeneste nu"] = "Update streaming service now",
        ["Opdatér ved opstart"] = "Update on startup",
        ["Afspil seneste ved opstart"] = "Play latest on startup",
        ["Søg i TV-Guide"] = "Search TV Guide",
        ["Find sport-stream"] = "Find sports stream",
        ["Tilføj TV-Guide"] = "Add TV Guide",
        ["Redigér TV-Guide"] = "Edit TV Guide",
        ["Opdatér TV-Guide"] = "Update TV Guide",
        ["Opdatér TV-Guide nu"] = "Update TV Guide now",
        ["Tidszone"] = "Time zone",
        ["Lokation..."] = "Location...",
        ["Bufferstørrelse"] = "Buffer size",
        ["Lille"] = "Small",
        ["Mellem"] = "Medium",
        ["Stor"] = "Large",
        ["Skjul sidebjælke"] = "Hide sidebar",
        ["Optagelse og download"] = "Recording and download",
        ["Planlagte optagelser"] = "Scheduled recordings",
        ["Vælg mappe..."] = "Choose folder...",
        ["Notifikationer"] = "Notifications",
        ["3,2,1 dag(e) inden udløb"] = "3,2,1 day(s) before expiry",
        ["3,2,1,0 dag(e) inden udløb"] = "3,2,1,0 day(s) before expiry",
        ["Test notifikation"] = "Test notification",
        ["Tjek udløbsdato"] = "Check expiry date",
        ["Favoritter"] = "Favorites",
        ["Lokale videoer"] = "Local videos",
        ["Lokale"] = "Local",
        ["Slå til"] = "Enable",
        ["Vælg ny placering"] = "Choose new location",
        ["Importer..."] = "Import...",
        ["Eksporter..."] = "Export...",
        ["Ryd favoritter"] = "Clear favorites",
        ["Kanaler"] = "Channels",
        ["TV"] = "TV",
        ["TV (Favoritter)"] = "TV (Favorites)",
        ["Film"] = "Movies",
        ["Serier"] = "Series",
        ["Kompaktvisning"] = "Compact view",
        ["Vis aktuel udsendelse"] = "Show current program",
        ["Skjul"] = "Hide",
        ["Skjul kategorier"] = "Hide categories",
        ["Skjul faner"] = "Hide tabs",
        ["Skjul kanallogoer"] = "Hide channel logos",
        ["Vis Kanaler"] = "Show Channels",
        ["Vis TV"] = "Show TV",
        ["Vis Film"] = "Show Movies",
        ["Vis Serier"] = "Show Series",
        ["App-ikon"] = "App icon",
        ["App-banner"] = "App banner",
        ["Ryd cache"] = "Clear cache",
        ["Nulstil app"] = "Reset app",
        ["Tilføj favorit"] = "Add favorite",
        ["Tilføj til favoritter"] = "Add to favorites",
        ["Fjern fra favoritter"] = "Remove from favorites",
        ["Tilføj alle til favoritter"] = "Add all to favorites",
        ["Download alle episoder"] = "Download all episodes",
        ["Startfane"] = "Startup tab",
        ["Opstartsskærm"] = "Startup screen",
        ["Vis opstartsbillede"] = "Show startup image",
        ["Vis banner"] = "Show banner",
        ["Vis logoskærm"] = "Show logo screen",
        ["Simple faner"] = "Simple tabs",
        ["Vælg billede..."] = "Choose image...",
        ["Brug standard"] = "Use default",
        ["Indsæt TV-Guide"] = "Insert TV Guide",
        ["Nulstil TV-Guide"] = "Reset TV Guide",
        ["Se originalt navn"] = "Show original name",
        ["Omdøb"] = "Rename",
        ["Flyt op"] = "Move up",
        ["Flyt ned"] = "Move down",
        ["Kanalbillede..."] = "Channel image...",
        ["Fjern kanalbillede"] = "Remove channel image",
        ["Tilføj sæson til favoritter"] = "Add season to favorites",
        ["Tilføj serie til favoritter"] = "Add series to favorites",
        ["Tilføj episode til favoritter"] = "Add episode to favorites",
        ["Download sæson"] = "Download season",
        ["Download serie"] = "Download series",
        ["Download episode"] = "Download episode",
        ["Tilbage"] = "Back",
        ["◀ Tilbage"] = "◀ Back",
        ["Søg:"] = "Search:",
        ["Søg"] = "Search",
        ["Ryd"] = "Clear",
        ["Optagelse i gang"] = "Recording in progress",
        ["Undertekster"] = "Subtitles",
        ["Lydspor"] = "Audio tracks",
        ["Optag"] = "Record",
        ["Stop optagelse"] = "Stop recording",
        ["Annuller optagelse"] = "Cancel recording",
        ["Optag fra nu"] = "Record from now",
        ["Optag udsendelse"] = "Record program",
        ["TV-Guide"] = "TV Guide",
        ["Se LIVE"] = "Watch LIVE",
        ["Fuld skærm"] = "Fullscreen",
        ["Luk fuld skærm"] = "Exit fullscreen",
        ["Lydløs"] = "Mute",
        ["Lyd til"] = "Sound on",
        ["Slå lyd til"] = "Turn sound on",
        ["Afspil"] = "Play",
        ["Pause"] = "Pause",
        ["Afspil i VLC"] = "Play in VLC",
        ["Stop"] = "Stop",
        ["Afspil i Stream"] = "Play in Stream",
        ["Annuller"] = "Cancel",
        ["Gem"] = "Save",
        ["OK"] = "OK",
        ["Vælg"] = "Select",
        ["Næste"] = "Next",
        ["Annuller download"] = "Cancel download",
        ["Pause download"] = "Pause download",
        ["Genoptag download"] = "Resume download",
        ["Ryd downloads"] = "Clear downloads",
        ["Færdig"] = "Done",
        ["Annulleret"] = "Canceled",
        ["Fejlede"] = "Failed",
        ["Downloader"] = "Downloading",
        ["Ingen streamingtjenester"] = "No streaming services",
        ["Ingen TV-Guide"] = "No TV Guide",
        ["Der er ikke tilføjet nogen TV-Guides endnu. Tilføj en TV-Guide under Indstillinger > TV-Guide, før du søger."] = "No TV Guides have been added yet. Add a TV Guide under Settings > TV Guide before searching.",
        ["Ingen favoritkanaler fundet."] = "No favorite channels found.",
        ["Ingen TV-Guide fundet for denne kanal."] = "No TV Guide found for this channel.",
        ["Ingen TV-Guide de næste 48 timer for denne kanal"] = "No TV Guide for the next 48 hours for this channel",
        ["Ingen kanaler med TV-Guide fundet."] = "No channels with TV Guide found.",
        ["Klar"] = "Ready",
        ["Klar."] = "Ready.",
        ["Standard loadingskærm valgt."] = "Default loading screen selected.",
        ["TV-Guide tilføjet."] = "TV Guide added.",
        ["TV-Guide ændringer gemt."] = "TV Guide changes saved.",
        ["TV-Guide er opdateret"] = "TV Guide updated",
        ["TV-Guide opdateret"] = "TV Guide updated",
        ["TV-Guide opdateres..."] = "TV Guide updating...",
        ["Streamingtjeneste(r) er opdateret"] = "Streaming service(s) updated",
        ["Streamingtjeneste er opdateret"] = "Streaming service updated",
        ["Streamingtjeneste opdateret"] = "Streaming service updated",
        ["Streamingtjeneste opdateres..."] = "Streaming service updating...",
        ["Opdatér alt"] = "Update all",
        ["Alt opdateres..."] = "Updating all...",
        ["Alt er opdateret"] = "All updated",
        ["Der er ingen streamingtjenester eller TV-Guides at opdatere."] = "There are no streaming services or TV Guides to update.",
        ["Opdatering fejlede."] = "Update failed.",
        ["Favoritter eksporteret."] = "Favorites exported.",
        ["Favoritter importeret."] = "Favorites imported.",
        ["Download færdig"] = "Download complete",
        ["Downloads færdige"] = "Downloads complete",
        ["Download annulleret."] = "Download canceled.",
        ["Optagelse gemt"] = "Recording saved",
        ["Tilbage på LIVE"] = "Back to LIVE",
        ["Udviklet af Lars Gade"] = "Developed by Lars Gade"
    };

    private static readonly IReadOnlyDictionary<string, string> DanishUiTranslations = EnglishUiTranslations
        .GroupBy(pair => pair.Value, StringComparer.Ordinal)
        .ToDictionary(group => group.Key, group => group.First().Key, StringComparer.Ordinal);

    private bool IsEnglish => _appLanguage == AppLanguage.English;

    private string L(string danish, string english) => IsEnglish ? english : danish;

    private string TranslateUiText(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }

        var dictionary = IsEnglish ? EnglishUiTranslations : DanishUiTranslations;
        if (dictionary.TryGetValue(text, out var translated))
        {
            return translated;
        }

        return TranslateDynamicUiText(text);
    }

    private string TranslateDynamicUiText(string text)
    {
        if (IsEnglish)
        {
            if (text.StartsWith("Vælg mappe... (", StringComparison.Ordinal)) return text.Replace("Vælg mappe", "Choose folder");
            if (text.StartsWith("Caster til: ", StringComparison.Ordinal)) return text.Replace("Caster til: ", "Casting to: ");
            if (text.StartsWith("Afspiller: ", StringComparison.Ordinal)) return text.Replace("Afspiller: ", "Playing: ");
            if (text.StartsWith("Downloader ", StringComparison.Ordinal)) return text.Replace("Downloader ", "Downloading ").Replace(" af ", " of ");
            if (text.StartsWith("Downloader: ", StringComparison.Ordinal)) return text.Replace("Downloader: ", "Downloading: ");
            if (text.StartsWith("Side ", StringComparison.Ordinal)) return text.Replace("Side ", "Page ");
        }
        else
        {
            if (text.StartsWith("Choose folder... (", StringComparison.Ordinal)) return text.Replace("Choose folder", "Vælg mappe");
            if (text.StartsWith("Casting to: ", StringComparison.Ordinal)) return text.Replace("Casting to: ", "Caster til: ");
            if (text.StartsWith("Playing: ", StringComparison.Ordinal)) return text.Replace("Playing: ", "Afspiller: ");
            if (text.StartsWith("Downloading ", StringComparison.Ordinal)) return text.Replace("Downloading ", "Downloader ").Replace(" of ", " af ");
            if (text.StartsWith("Downloading: ", StringComparison.Ordinal)) return text.Replace("Downloading: ", "Downloader: ");
            if (text.StartsWith("Page ", StringComparison.Ordinal)) return text.Replace("Page ", "Side ");
        }

        return text;
    }

    private void ApplyLanguageRecursive(Control parent)
    {
        foreach (Control control in parent.Controls)
        {
            if (control is not TabPage && !string.IsNullOrEmpty(control.Text))
            {
                control.Text = TranslateUiText(control.Text);
            }

            if (control.ContextMenuStrip is not null)
            {
                ApplyLanguageToToolStripItems(control.ContextMenuStrip.Items);
            }

            ApplyLanguageRecursive(control);
        }
    }

    private void ApplyLanguageToToolStripItems(ToolStripItemCollection items)
    {
        foreach (ToolStripItem item in items)
        {
            if (!string.IsNullOrEmpty(item.Text))
            {
                item.Text = TranslateUiText(item.Text);
            }

            if (item is ToolStripMenuItem menuItem)
            {
                ApplyLanguageToToolStripItems(menuItem.DropDownItems);
            }
        }
    }


    private void SetAppLanguage(AppLanguage language)
    {
        if (_appLanguage == language)
        {
            return;
        }

        _appLanguage = language;
        ApplyLanguage();
        ApplyTheme();
        SaveState();
        ShowTemporaryStatus(L("Sprog ændret.", "Language changed."), 5000);
    }

    private void ApplyLanguage()
    {
        _settingsMenu.ToolTipText = L("Indstillinger", "Settings");
        _credentialsButton.Text = L("Streamingtjeneste", "Streaming service");
        _addPlaylistButton.Text = L("Tilføj streamingtjeneste", "Add streaming service");
        _editPlaylistButton.Text = L("Redigér streamingtjeneste", "Edit streaming service");
        _refreshPlaylistMenu.Text = L("Opdatér streamingtjeneste", "Update streaming service");
        _refreshPlaylistNowButton.Text = L("Opdatér nu", "Update now");
        _refreshPlaylistOnStartupButton.Text = L("Opdatér ved opstart", "Update on startup");
        _refreshEpgMenu.Text = "TV-Guide";
        _addEpgSourceButton.Text = L("Tilføj TV-Guide", "Add TV Guide");
        _editEpgSourceButton.Text = L("Redigér TV-Guide", "Edit TV Guide");
        _refreshEpgRefreshMenu.Text = L("Opdatér TV-Guide", "Update TV Guide");
        _refreshEpgNowButton.Text = L("Opdatér nu", "Update now");
        _refreshEpgOnStartupButton.Text = L("Opdatér ved opstart", "Update on startup");
        _sportsEventsButton.Text = L("Søg i TV-Guide", "Search TV Guide");
        _findSportsStreamButton.Text = L("Find sport-stream", "Find sports stream");
        _epgTimezoneMenu.Text = L("Tidszone", "Time zone");
        _epgTimezoneLocationButton.Text = L("Lokation...", "Location...");
        _bufferSizeMenu.Text = L("Bufferstørrelse", "Buffer size");
        _bufferSizeSmallButton.Text = L("Lille", "Small");
        _bufferSizeMediumButton.Text = L("Mellem", "Medium");
        _bufferSizeLargeButton.Text = L("Stor", "Large");
        _toggleSidebarButton.Text = L("Skjul sidebjælke", "Hide sidebar");
        _recordingMenu.Text = L("Optagelse og download", "Recording and download");
        _scheduledRecordingsButton.Text = L("Planlagte optagelser", "Scheduled recordings");
        _recordingFolderButton.Text = L("Vælg mappe...", "Choose folder...");
        _notificationsMenu.Text = L("Notifikationer", "Notifications");
        _expiryNotificationButton.Text = L("3,2,1,0 dag(e) inden udløb", "3,2,1,0 day(s) before expiry");
        _testExpiryNotificationButton.Text = L("Test notifikation", "Test notification");
        _checkExpiryButton.Text = L("Tjek udløbsdato", "Check expiry date");
        _favoritesTransferMenu.Text = L("Favoritter", "Favorites");
        _localVideosMenu.Text = L("Lokale videoer", "Local videos");
        _localVideosEnableButton.Text = L("Slå til", "Enable");
        _localVideosChooseFolderButton.Text = L("Vælg ny placering", "Choose new location");
        _importFavoritesButton.Text = L("Importer...", "Import...");
        _exportFavoritesButton.Text = L("Eksporter...", "Export...");
        _clearFavoritesMenu.Text = L("Ryd favoritter", "Clear favorites");
        _clearChannelFavoritesButton.Text = L("TV", "TV");
        _clearMovieFavoritesButton.Text = L("Film", "Movies");
        _clearSeriesFavoritesButton.Text = L("Serier", "Series");
        _compactFavoritesViewButton.Text = L("Kompaktvisning", "Compact view");
        _showCurrentProgramInFavoritesButton.Text = L("Vis aktuel udsendelse", "Show current program");
        _autoPlayNextEpisodeButton.Text = L("Afspil automatisk næste episode", "Auto-play next episode");
        _resetWatchedEpisodesButton.Text = L("Nulstil sete", "Reset watched");
        _hideMenu.Text = L("Skjul", "Hide");
        _hideCategoriesButton.Text = L("Skjul kategorier", "Hide categories");
        _hideTabsButton.Text = L("Skjul faner", "Hide tabs");
        _hideChannelLogosButton.Text = L("Skjul kanallogoer", "Hide channel logos");
        _showChannelsTabButton.Text = L("Vis TV", "Show TV");
        _showMoviesTabButton.Text = L("Vis Film", "Show Movies");
        _showSeriesTabButton.Text = L("Vis Serier", "Show Series");
        _refreshAllButton.Text = L("Opdatér alt", "Update all");
        _startupTabMenu.Text = L("Startfane", "Startup tab");
        _playOnStartupButton.Text = L("Afspil seneste ved opstart", "Play latest on startup");
        _subtitleDefaultsMenu.Text = L("Undertekster", "Subtitles");
        _audioDefaultsMenu.Text = L("Lydspor", "Audio tracks");
        BuildDefaultTrackMenus();
        _startupChannels.Text = L("TV", "TV");
        _startupMovies.Text = L("Film", "Movies");
        _startupSeries.Text = L("Serier", "Series");
        _startupLocalVideos.Text = L("Lokale videoer", "Local videos");
        _startupFavorites.Text = L("Favoritter", "Favorites");
        _startupFavoritesChannels.Text = L("TV", "TV");
        _startupFavoritesMovies.Text = L("Film", "Movies");
        _startupFavoritesSeries.Text = L("Serier", "Series");
        _appIconButton.Text = L("App-ikon", "App icon");
        _appLogoButton.Text = L("App-banner", "App banner");
        _startupSplashMenu.Text = L("Opstartsskærm", "Startup screen");
        _startupSplashEnabledButton.Text = L("Vis opstartsbillede", "Show startup image");
        _showAppBannerButton.Text = L("Vis banner", "Show banner");
        _showLogoScreenButton.Text = L("Vis logoskærm", "Show logo screen");
        _simpleTabsButton.Text = L("Simple faner", "Simple tabs");
        _startupSplashImageButton.Text = L("Vælg billede...", "Choose image...");
        _startupSplashUseDefaultButton.Text = L("Brug standard", "Use default");
        _languageMenu.Text = "App-sprog/App-language";
        _windowsViewMenu.Text = L("Windows-visning", "Windows view");
        _openWithWindowsButton.Text = L("Åbn med Windows", "Open with Windows");
        _minimizeCloseToTrayButton.Text = L("Minimer/Luk til meddelelsesområde", "Minimize/close to notification area");
        _openMinimizedButton.Text = L("Åbn minimeret", "Open minimized");
        _trayOnlyButton.Text = L("Vis kun i meddelelsesområdet", "Show only in notification area");
        _exitStreamTrayButton.Text = L("Luk Stream", "Exit Stream");
        _languageDanishButton.Text = "Dansk";
        _languageEnglishButton.Text = "English";
        _clearCacheButton.Text = L("Ryd cache", "Clear cache");
        _resetAppButton.Text = L("Nulstil app", "Reset app");
        _favoriteButton.Text = L("Tilføj favorit", "Add favorite");
        _downloadButton.Text = L("Download", "Download");
        _subtitleButton.Text = L("Undertekster", "Subtitles");
        _audioButton.Text = L("Lydspor", "Audio tracks");
        _recordButton.Text = _recordButton.Text == "Stop optagelse" || _recordButton.Text == "Stop recording"
            ? L("Stop optagelse", "Stop recording")
            : L("Optag", "Record");
        _tvGuideButton.Text = "TV-Guide";
        _sidebarSportStreamButton.AccessibleName = L("Find sport-stream", "Find sports stream");
        _sidebarTvGuideSearchButton.AccessibleName = L("Søg i TV-Guide", "Search TV Guide");
        _sidebarTvGuideButton.AccessibleName = "TV-Guide";
        _seeLiveButton.Text = "LIVE";
        _fullscreenButton.Text = _fullscreenForm is not null
            ? L("Luk fuld skærm", "Exit fullscreen")
            : L("Fuld skærm", "Fullscreen");
        ApplyCastButtonVisualState();
        _stopPlaybackButton.Text = L("Stop", "Stop");
        ApplyPlaybackButtonImage(_subtitleButton, SubtitlesButtonImageFileName, L("Undertekster", "Subtitles"));
        ApplyPlaybackButtonImage(_audioButton, AudioTrackButtonImageFileName, L("Lydspor", "Audio tracks"));
        UpdateRecordButtonIcon();
        UpdateRecordButtonContextMenuText();
        ConfigureTvGuideButton();
        _sidebarSportStreamButton.Image = GetButtonImage(SportStreamButtonImageFileName, SidebarIconScale);
        _sidebarTvGuideSearchButton.Image = GetButtonImage(SearchLabelImageFileName, SidebarIconScale);
        _sidebarTvGuideButton.Image = GetButtonImage(TvGuideButtonImageFileName, SidebarIconScale);
        ApplyPlaybackButtonImage(_stopPlaybackButton, StopButtonImageFileName, L("Stop", "Stop"));
        ApplyPlaybackButtonImage(_fullscreenButton, _fullscreenForm is null ? FullscreenButtonImageFileName : ExitFullscreenButtonImageFileName, _fullscreenForm is null ? L("Fuld skærm", "Fullscreen") : L("Luk fuld skærm", "Exit fullscreen"));
        _sportsBrowserCloseButton.Text = L("Luk", "Close");
        _expiryPopupCloseButton.Text = "OK";
        UpdatePlayPauseButtonText();
        UpdateMuteButtonIcon();
        UpdateVlcButtonState();
        UpdateRecordingFolderMenuText();
        _cancelDownloadButton.Text = L("Annuller", "Cancel");
        ApplyPlaybackButtonImage(_channelsBackButton, BackButtonImageFileName, L("Tilbage", "Back"));
        ApplyPlaybackButtonImage(_localVideosBackButton, BackButtonImageFileName, L("Tilbage", "Back"));
        ApplyPlaybackButtonImage(_localPicturesBackButton, BackButtonImageFileName, L("Tilbage", "Back"));
        ApplyPlaybackButtonImage(_seriesBackButton, BackButtonImageFileName, L("Tilbage", "Back"));
        ApplyPlaybackButtonImage(_favoritesSeriesBackButton, BackButtonImageFileName, L("Tilbage", "Back"));
        ApplyPlaybackButtonImage(_epgBackButton, PreviousPictureButtonImageFileName, L("Tilbage", "Back"));
        ApplyPlaybackButtonImage(_epgForwardButton, NextPictureButtonImageFileName, L("Frem", "Forward"));
        ApplyPlaybackButtonImage(_channelsPrevPageButton, PreviousPictureButtonImageFileName, L("Forrige side", "Previous page"));
        ApplyPlaybackButtonImage(_channelsNextPageButton, NextPictureButtonImageFileName, L("Næste side", "Next page"));
        ApplyPlaybackButtonImage(_moviesPrevPageButton, PreviousPictureButtonImageFileName, L("Forrige side", "Previous page"));
        ApplyPlaybackButtonImage(_moviesNextPageButton, NextPictureButtonImageFileName, L("Næste side", "Next page"));
        ApplyPlaybackButtonImage(_seriesPrevPageButton, PreviousPictureButtonImageFileName, L("Forrige side", "Previous page"));
        ApplyPlaybackButtonImage(_seriesNextPageButton, NextPictureButtonImageFileName, L("Næste side", "Next page"));
        ApplyPlaybackButtonImage(_favoritesPrevPageButton, PreviousPictureButtonImageFileName, L("Forrige side", "Previous page"));
        ApplyPlaybackButtonImage(_favoritesNextPageButton, NextPictureButtonImageFileName, L("Næste side", "Next page"));
        _developerLabel.Text = L("Udviklet af Lars Gade", "Developed by Lars Gade");
        _searchLabel.Text = string.Empty;
        _searchLabel.Image = null;
        _searchLabel.Visible = false;
        _frontSearchBox.PlaceholderText = string.Empty;
        UpdateSearchPlaceholderText();
        UpdateFrontSearchBoxVerticalPadding();
        UpdateClearSearchIconVisibility();
        ApplySearchButtonImage(_clearSearchButton, ClearSearchButtonImageFileName, L("Ryd", "Clear"));
        _activeRecordingsStatusLink.Text = L("Optagelse i gang", "Recording in progress");
        if (_channelsTabPage is not null) _channelsTabPage.Text = L("Kanaler", "Channels");
        if (_moviesTabPage is not null) _moviesTabPage.Text = L("Film", "Movies");
        if (_seriesTabPage is not null) _seriesTabPage.Text = L("Serier", "Series");
        if (_localVideosTabPage is not null) _localVideosTabPage.Text = L("Lokale videoer", "Local videos");
        _channelsTabButton.AccessibleName = L("TV", "TV");
        _moviesTabButton.AccessibleName = L("Film", "Movies");
        _seriesTabButton.AccessibleName = L("Serier", "Series");
        _localVideosTabButton.AccessibleName = L("Lokale videoer", "Local videos");
        _favoriteChannelsSubTabButton.AccessibleName = L("TV (Favoritter)", "TV (Favorites)");
        _favoriteMoviesSubTabButton.AccessibleName = L("Film (Favoritter)", "Movies (Favorites)");
        _favoriteSeriesSubTabButton.AccessibleName = L("Serier (Favoritter)", "Series (Favorites)");
        _localVideosTabButton.Text = string.Empty;
        if (_favoritesTabPage is not null) _favoritesTabPage.Text = L("Favoritter", "Favorites");
        if (_favoritesSubTabs.TabPages["Kanaler"] is { } favoriteChannelsTab) favoriteChannelsTab.Text = L("Kanaler", "Channels");
        if (_favoritesSubTabs.TabPages["Film"] is { } favoriteMoviesTab) favoriteMoviesTab.Text = L("Film", "Movies");
        if (_favoritesSubTabs.TabPages["Serier"] is { } favoriteSeriesTab) favoriteSeriesTab.Text = L("Serier", "Series");
        if (_favoritesGrid.Columns.Contains("name")) _favoritesGrid.Columns["name"].HeaderText = L("Kanal", "Channel");
        if (_favoritesGrid.Columns.Contains("epg")) _favoritesGrid.Columns["epg"].HeaderText = "TV-Guide";
        UpdateClockAndDateLabels();
        ApplySearchFilter();
        _languageDanishButton.Checked = _appLanguage == AppLanguage.Danish;
        _languageEnglishButton.Checked = _appLanguage == AppLanguage.English;
        _languageDanishButton.CheckOnClick = false;
        _languageEnglishButton.CheckOnClick = false;
        ApplyLanguageRecursive(this);
        ApplyLanguageToToolStripItems(_settingsMenu.DropDownItems);
        ConfigureFullscreenButton();
        ApplyRefreshMenuTextColor();
    }

    private void EditHiddenCategories()
    {
        using var scopeDialog = new Form
        {
            Text = "Skjul kategorier",
            Width = 360,
            Height = 220,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedToolWindow
        };

        var channelsOption = new RadioButton { Text = "TV", Checked = true, AutoSize = true };
        var moviesOption = new RadioButton { Text = "Film", AutoSize = true };
        var seriesOption = new RadioButton { Text = "Serier", AutoSize = true };
        var optionsPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(16) };
        optionsPanel.Controls.Add(channelsOption);
        optionsPanel.Controls.Add(moviesOption);
        optionsPanel.Controls.Add(seriesOption);

        var scopeButtons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8) };
        var scopeOkButton = new Button { Text = "Næste", DialogResult = DialogResult.OK, AutoSize = true };
        var scopeCancelButton = new Button { Text = "Annuller", DialogResult = DialogResult.Cancel, AutoSize = true };
        scopeButtons.Controls.Add(scopeOkButton);
        scopeButtons.Controls.Add(scopeCancelButton);

        scopeDialog.AcceptButton = scopeOkButton;
        scopeDialog.CancelButton = scopeCancelButton;
        scopeDialog.Controls.Add(optionsPanel);
        scopeDialog.Controls.Add(scopeButtons);
        CenterButtonTextRecursive(scopeDialog);
        ApplyDialogTheme(scopeDialog);

        if (ShowInMainWindowDialog(scopeDialog) != DialogResult.OK)
        {
            return;
        }

        if (channelsOption.Checked)
        {
            EditChannelsHiddenCategories();
            return;
        }

        if (moviesOption.Checked)
        {
            EditNamedHiddenCategories("Skjul filmkategorier", _allMovies, _hiddenMovieCategories, ExtractMovieCategory);
            return;
        }

        EditNamedHiddenCategories("Skjul seriekategorier", _allSeries, _hiddenSeriesCategories, ExtractSeriesCategory);
    }

    private void EditChannelsHiddenCategories()
    {
        var categories = _allChannels
            .Where(x => !string.IsNullOrWhiteSpace(x.CategoryId))
            .GroupBy(x => x.CategoryId!)
            .Select(g => new { Id = g.Key, Name = g.Select(x => x.CategoryName).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? g.Key })
            .OrderBy(x => x.Name)
            .ToList();

        if (categories.Count == 0)
        {
            ShowAppMessage("Ingen kategorier fundet endnu. Indlæs en streamingtjeneste først.");
            return;
        }

        using var dialog = new Form
        {
            Text = "Skjul kategorier (Kanaler)",
            Width = 460,
            Height = 520,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.SizableToolWindow
        };

        var checkedList = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true };
        foreach (var category in categories)
        {
            var index = checkedList.Items.Add(new CategoryListItem(category.Id, category.Name, 0));
            checkedList.SetItemChecked(index, _hiddenCategoryIds.Contains(category.Id));
        }

        if (!ShowCategorySelectionDialog(dialog, checkedList))
        {
            return;
        }

        _hiddenCategoryIds.Clear();
        for (var i = 0; i < checkedList.Items.Count; i++)
        {
            if (checkedList.GetItemChecked(i) && checkedList.Items[i] is CategoryListItem item && !string.IsNullOrWhiteSpace(item.Id))
            {
                _hiddenCategoryIds.Add(item.Id);
            }
        }

        SaveState();
        ApplySearchFilter();
        QueueEpgRefreshInBackground();
    }

    private void EditNamedHiddenCategories(string dialogTitle, IReadOnlyList<PlaylistItem> source, HashSet<string> hiddenTargets, Func<string, string?> getCategory)
    {
        var categories = source
            .Select(x => getCategory(x.Name))
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x)
            .ToList();

        if (categories.Count == 0)
        {
            ShowAppMessage("Ingen kategorier fundet endnu. Indlæs en streamingtjeneste først.");
            return;
        }

        using var dialog = new Form
        {
            Text = dialogTitle,
            Width = 460,
            Height = 520,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.SizableToolWindow
        };

        var checkedList = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true };
        foreach (var category in categories)
        {
            var index = checkedList.Items.Add(category);
            checkedList.SetItemChecked(index, hiddenTargets.Contains(category));
        }

        if (!ShowCategorySelectionDialog(dialog, checkedList))
        {
            return;
        }

        hiddenTargets.Clear();
        for (var i = 0; i < checkedList.Items.Count; i++)
        {
            if (checkedList.GetItemChecked(i) && checkedList.Items[i] is string value && !string.IsNullOrWhiteSpace(value))
            {
                hiddenTargets.Add(value);
            }
        }

        SaveState();
        ApplySearchFilter();
    }

    private bool ShowCategorySelectionDialog(Form dialog, CheckedListBox checkedList)
    {
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8) };
        var okButton = new Button { Text = "Gem", DialogResult = DialogResult.OK, AutoSize = true };
        var cancelButton = new Button { Text = "Annuller", DialogResult = DialogResult.Cancel, AutoSize = true };
        buttons.Controls.Add(okButton);
        buttons.Controls.Add(cancelButton);

        var selectAllPanel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 36, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(8, 6, 8, 0) };
        var selectAllCheckBox = new CheckBox { Text = "Vælg alle", AutoSize = true, ThreeState = true };
        var updatingSelectAll = false;
        selectAllPanel.Controls.Add(selectAllCheckBox);

        void UpdateSelectAllCheckBox()
        {
            updatingSelectAll = true;
            var checkedCount = checkedList.CheckedItems.Count;
            selectAllCheckBox.CheckState = checkedCount == 0
                ? CheckState.Unchecked
                : checkedCount == checkedList.Items.Count
                    ? CheckState.Checked
                    : CheckState.Indeterminate;
            updatingSelectAll = false;
        }

        selectAllCheckBox.CheckStateChanged += (_, _) =>
        {
            if (updatingSelectAll || selectAllCheckBox.CheckState == CheckState.Indeterminate)
            {
                return;
            }

            for (var i = 0; i < checkedList.Items.Count; i++)
            {
                checkedList.SetItemChecked(i, selectAllCheckBox.Checked);
            }
        };
        checkedList.ItemCheck += (_, _) => checkedList.BeginInvoke((System.Windows.Forms.MethodInvoker)UpdateSelectAllCheckBox);
        UpdateSelectAllCheckBox();

        dialog.AcceptButton = okButton;
        dialog.CancelButton = cancelButton;
        dialog.Controls.Add(checkedList);
        dialog.Controls.Add(selectAllPanel);
        dialog.Controls.Add(buttons);
        CenterButtonTextRecursive(dialog);
        ApplyDialogTheme(dialog);

        return ShowInMainWindowDialog(dialog) == DialogResult.OK;
    }

    private static bool IsHiddenByNamedCategory(string name, HashSet<string> hiddenCategories, Func<string, string?> categorySelector)
    {
        if (hiddenCategories.Count == 0)
        {
            return false;
        }

        var category = categorySelector(name);
        return !string.IsNullOrWhiteSpace(category) && hiddenCategories.Contains(category);
    }

    private static string? ExtractMovieCategory(string name)
    {
        return ExtractBeforeDash(name);
    }

    private static string? ExtractSeriesCategory(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var trimmed = name.Trim();
        if (trimmed.StartsWith("[", StringComparison.Ordinal))
        {
            var end = trimmed.IndexOf(']');
            if (end > 1)
            {
                return trimmed.Substring(0, end + 1).Trim();
            }
        }

        return ExtractBeforeDash(trimmed);
    }

    private static string? ExtractBeforeDash(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var idx = name.IndexOf('-');
        if (idx <= 0)
        {
            return null;
        }

        var prefix = name[..idx].Trim();
        return string.IsNullOrWhiteSpace(prefix) ? null : prefix;
    }

    private void UpdateRecordingFolderMenuText()
    {
        _recordingFolderButton.Text = $"{L("Vælg mappe", "Choose folder")}... ({_recordingsFolderPath})";
    }

    private static TimeZoneInfo? GetCopenhagenTimeZone()
    {
        var timezoneIds = new[] { "Europe/Copenhagen", "Romance Standard Time" };
        foreach (var timezoneId in timezoneIds)
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(timezoneId);
            }
            catch (TimeZoneNotFoundException)
            {
                // Try next id.
            }
            catch (InvalidTimeZoneException)
            {
                // Try next id.
            }
        }

        return null;
    }

    private static int GetCopenhagenUtcOffsetHours(DateTime utc)
    {
        utc = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        var copenhagenTimeZone = GetCopenhagenTimeZone();
        if (copenhagenTimeZone is null)
        {
            return IsCopenhagenDaylightSavingTimeFallback(utc) ? 2 : 1;
        }

        return (int)Math.Round(copenhagenTimeZone.GetUtcOffset(utc).TotalHours);
    }

    private static int GetCopenhagenUtcOffsetHours()
    {
        return GetCopenhagenUtcOffsetHours(DateTime.UtcNow);
    }

    private static DateTime ConvertUtcToCopenhagenTime(DateTime utc)
    {
        utc = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        var copenhagenTimeZone = GetCopenhagenTimeZone();
        return copenhagenTimeZone is null
            ? utc.AddHours(GetCopenhagenUtcOffsetHours(utc))
            : TimeZoneInfo.ConvertTimeFromUtc(utc, copenhagenTimeZone);
    }

    private static bool IsCopenhagenDaylightSavingTimeFallback(DateTime utc)
    {
        var year = utc.Year;
        var dstStartUtc = GetLastSundayOfMonthUtc(year, 3, 1);
        var dstEndUtc = GetLastSundayOfMonthUtc(year, 10, 1);
        return utc >= dstStartUtc && utc < dstEndUtc;
    }

    private static DateTime GetLastSundayOfMonthUtc(int year, int month, int hour)
    {
        var date = new DateTime(year, month, DateTime.DaysInMonth(year, month), hour, 0, 0, DateTimeKind.Utc);
        while (date.DayOfWeek != DayOfWeek.Sunday)
        {
            date = date.AddDays(-1);
        }

        return date;
    }

    private static int NormalizeSavedEpgTimeOffsetHours(int? savedOffsetHours, bool savedOffsetIsManual)
    {
        if (savedOffsetHours is null)
        {
            return 0;
        }

        if (savedOffsetIsManual)
        {
            return savedOffsetHours.Value;
        }

        // Older versions could save the full Danish UTC offset (UTC+1/UTC+2)
        // instead of a manual adjustment. Treat non-manual saved values as legacy
        // state and return to automatic Copenhagen time by default.
        return 0;
    }

    private static string FormatUtcOffset(double hours)
    {
        var sign = hours >= 0 ? "+" : "-";
        var absolute = Math.Abs(hours);
        var wholeHours = (int)Math.Floor(absolute);
        var minutes = (int)Math.Round((absolute - wholeHours) * 60);
        if (minutes == 60)
        {
            wholeHours++;
            minutes = 0;
        }

        return minutes == 0
            ? $"UTC{sign}{wholeHours}"
            : $"UTC{sign}{wholeHours}:{minutes:00}";
    }

    private static string FormatEpgDate(DateTime dateTime)
    {
        var month = CultureInfo.GetCultureInfo("da-DK")
            .DateTimeFormat
            .GetAbbreviatedMonthName(dateTime.Month)
            .TrimEnd('.')
            .ToLowerInvariant();
        return $"{dateTime.Day}. {month}.";
    }

    private TimeZoneInfo? GetConfiguredTimeZone()
    {
        if (!string.IsNullOrWhiteSpace(_appTimeZoneId))
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(_appTimeZoneId);
            }
            catch (TimeZoneNotFoundException)
            {
                // Fall back to Copenhagen below.
            }
            catch (InvalidTimeZoneException)
            {
                // Fall back to Copenhagen below.
            }
        }

        return GetCopenhagenTimeZone();
    }

    private DateTime ConvertUtcToConfiguredTime(DateTime utc)
    {
        utc = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        var configuredTimeZone = GetConfiguredTimeZone();
        return configuredTimeZone is null
            ? utc.AddHours(GetCopenhagenUtcOffsetHours(utc))
            : TimeZoneInfo.ConvertTimeFromUtc(utc, configuredTimeZone);
    }

    private double GetConfiguredUtcOffsetHours(DateTime utc)
    {
        utc = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        var configuredTimeZone = GetConfiguredTimeZone();
        return configuredTimeZone is null
            ? GetCopenhagenUtcOffsetHours(utc)
            : configuredTimeZone.GetUtcOffset(utc).TotalHours;
    }

    private DateTime GetEpgDisplayTime(DateTime utc)
    {
        return ConvertUtcToConfiguredTime(utc).AddHours(_epgTimeOffsetHours);
    }

    private DateTime GetCurrentEpgTime()
    {
        return GetEpgDisplayTime(DateTime.UtcNow);
    }

    private void ApplyRefreshMenuTextColor()
    {
        var foreColor = _darkMode ? Color.White : SystemColors.ControlText;
        foreach (var item in new ToolStripItem[]
        {
            _refreshPlaylistMenu,
            _refreshPlaylistNowButton,
            _refreshPlaylistOnStartupButton,
            _refreshEpgMenu,
            _sportsEventsButton,
            _addEpgSourceButton,
            _editEpgSourceButton,
            _refreshEpgRefreshMenu,
            _refreshEpgNowButton,
            _refreshEpgOnStartupButton,
            _languageMenu,
            _languageDanishButton,
            _languageEnglishButton
        })
        {
            item.ForeColor = foreColor;
        }
    }

    private void PopulateRefreshPlaylistNowMenu()
    {
        ApplyRefreshMenuTextColor();
        _refreshPlaylistNowButton.DropDownItems.Clear();
        var profiles = GetPlaylistProfiles().ToList();
        if (profiles.Count == 0)
        {
            _refreshPlaylistNowButton.DropDownItems.Add(new ToolStripMenuItem(L("Ingen streamingtjenester", "No streaming services")) { Enabled = false, ForeColor = _darkMode ? Color.White : SystemColors.ControlText });
            return;
        }

        _refreshPlaylistNowButton.DropDownItems.Add(CreateMenuItem(L("Alle", "All"), async () => await RefreshAsync(profiles)));
        _refreshPlaylistNowButton.DropDownItems.Add(new ToolStripSeparator());
        foreach (var profile in profiles)
        {
            _refreshPlaylistNowButton.DropDownItems.Add(CreateMenuItem(profile.Name, async () => await RefreshAsync(new[] { profile })));
        }
    }

    private void PopulateRefreshPlaylistStartupMenu()
    {
        ApplyRefreshMenuTextColor();
        _refreshPlaylistOnStartupButton.DropDownItems.Clear();
        var profiles = GetPlaylistProfiles().ToList();
        if (profiles.Count == 0)
        {
            _refreshPlaylistOnStartupButton.DropDownItems.Add(new ToolStripMenuItem(L("Ingen streamingtjenester", "No streaming services")) { Enabled = false, ForeColor = _darkMode ? Color.White : SystemColors.ControlText });
            return;
        }

        var allItem = new ToolStripMenuItem(L("Alle", "All")) { CheckOnClick = true, Checked = _refreshAllPlaylistsOnStartup, ForeColor = _darkMode ? Color.White : SystemColors.ControlText };
        allItem.CheckedChanged += (_, _) =>
        {
            _refreshAllPlaylistsOnStartup = allItem.Checked;
            if (_refreshAllPlaylistsOnStartup)
            {
                _refreshPlaylistOnStartupSourceKeys.Clear();
                foreach (var menuItem in _refreshPlaylistOnStartupButton.DropDownItems.OfType<ToolStripMenuItem>().Where(menuItem => !ReferenceEquals(menuItem, allItem)))
                {
                    menuItem.Checked = false;
                }
            }
            SaveState();
        };
        _refreshPlaylistOnStartupButton.DropDownItems.Add(allItem);
        _refreshPlaylistOnStartupButton.DropDownItems.Add(new ToolStripSeparator());

        foreach (var profile in profiles)
        {
            var item = new ToolStripMenuItem(profile.Name)
            {
                CheckOnClick = true,
                Checked = !_refreshAllPlaylistsOnStartup && _refreshPlaylistOnStartupSourceKeys.Contains(profile.SourceKey),
                ForeColor = _darkMode ? Color.White : SystemColors.ControlText
            };
            item.CheckedChanged += (_, _) =>
            {
                if (item.Checked)
                {
                    if (allItem.Checked)
                    {
                        allItem.Checked = false;
                    }
                    _refreshAllPlaylistsOnStartup = false;
                    _refreshPlaylistOnStartupSourceKeys.Add(profile.SourceKey);
                }
                else
                {
                    _refreshPlaylistOnStartupSourceKeys.Remove(profile.SourceKey);
                }
                SaveState();
            };
            _refreshPlaylistOnStartupButton.DropDownItems.Add(item);
        }
    }

    private void PopulateRefreshEpgNowMenu()
    {
        ApplyRefreshMenuTextColor();
        _refreshEpgNowButton.DropDownItems.Clear();
        var epgItems = GetEpgRefreshMenuItems().ToList();
        if (epgItems.Count == 0)
        {
            _refreshEpgNowButton.DropDownItems.Add(new ToolStripMenuItem(L("Ingen TV-Guide", "No TV Guide")) { Enabled = false, ForeColor = _darkMode ? Color.White : SystemColors.ControlText });
            return;
        }

        _refreshEpgNowButton.DropDownItems.Add(CreateMenuItem(L("Alle", "All"), async () => await RefreshEpgAsync(GetEpgLoadProfilesForKeys(null))));
        _refreshEpgNowButton.DropDownItems.Add(new ToolStripSeparator());
        foreach (var item in epgItems)
        {
            _refreshEpgNowButton.DropDownItems.Add(CreateMenuItem(item.Label, async () => await RefreshEpgAsync(GetEpgLoadProfilesForKeys(new HashSet<string>(StringComparer.OrdinalIgnoreCase) { item.Key }))));
        }
    }

    private void PopulateRefreshEpgStartupMenu()
    {
        ApplyRefreshMenuTextColor();
        _refreshEpgOnStartupButton.DropDownItems.Clear();
        var epgItems = GetEpgRefreshMenuItems().ToList();
        if (epgItems.Count == 0)
        {
            _refreshEpgOnStartupButton.DropDownItems.Add(new ToolStripMenuItem(L("Ingen TV-Guide", "No TV Guide")) { Enabled = false, ForeColor = _darkMode ? Color.White : SystemColors.ControlText });
            return;
        }

        var allItem = new ToolStripMenuItem(L("Alle", "All")) { CheckOnClick = true, Checked = _refreshAllEpgOnStartup, ForeColor = _darkMode ? Color.White : SystemColors.ControlText };
        allItem.CheckedChanged += (_, _) =>
        {
            _refreshAllEpgOnStartup = allItem.Checked;
            if (_refreshAllEpgOnStartup)
            {
                _refreshEpgOnStartupKeys.Clear();
                foreach (var menuItem in _refreshEpgOnStartupButton.DropDownItems.OfType<ToolStripMenuItem>().Where(menuItem => !ReferenceEquals(menuItem, allItem)))
                {
                    menuItem.Checked = false;
                }
            }
            SaveState();
        };
        _refreshEpgOnStartupButton.DropDownItems.Add(allItem);
        _refreshEpgOnStartupButton.DropDownItems.Add(new ToolStripSeparator());

        foreach (var epgItem in epgItems)
        {
            var item = new ToolStripMenuItem(epgItem.Label)
            {
                CheckOnClick = true,
                Checked = !_refreshAllEpgOnStartup && _refreshEpgOnStartupKeys.Contains(epgItem.Key),
                ForeColor = _darkMode ? Color.White : SystemColors.ControlText
            };
            item.CheckedChanged += (_, _) =>
            {
                if (item.Checked)
                {
                    if (allItem.Checked)
                    {
                        allItem.Checked = false;
                    }
                    _refreshAllEpgOnStartup = false;
                    _refreshEpgOnStartupKeys.Add(epgItem.Key);
                }
                else
                {
                    _refreshEpgOnStartupKeys.Remove(epgItem.Key);
                }
                SaveState();
            };
            _refreshEpgOnStartupButton.DropDownItems.Add(item);
        }
    }

    private ToolStripMenuItem CreateMenuItem(string text, Func<Task> action)
    {
        var item = new ToolStripMenuItem(text) { ForeColor = _darkMode ? Color.White : SystemColors.ControlText };
        item.Click += async (_, _) => await action();
        return item;
    }

    private IEnumerable<EpgRefreshMenuItem> GetEpgRefreshMenuItems()
    {
        foreach (var profile in GetPlaylistProfiles())
        {
            var urls = GetEpgUrlsForProfile(profile);
            foreach (var url in urls)
            {
                yield return new EpgRefreshMenuItem(CreateEpgSelectionKey(profile, url), GetTvGuideDisplayLabel(profile, url), profile, url);
            }
        }
    }

    private static string CreateEpgSelectionKey(PlaylistProfile profile, string epgUrl)
    {
        return $"{profile.SourceKey}{EpgSourceKeySeparator}{epgUrl.Trim()}";
    }

    private static string GetShortDisplayUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return "TV-Guide";
        }

        var trimmed = url.Trim();
        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
        {
            var path = uri.AbsolutePath.Trim('/');
            return string.IsNullOrWhiteSpace(path) ? uri.Host : $"{uri.Host}/{path.Split('/').Last()}";
        }

        return trimmed.Length <= 48 ? trimmed : trimmed[..45] + "...";
    }

    private IReadOnlyList<PlaylistProfile> GetSelectedStartupPlaylistProfiles()
    {
        var profiles = GetPlaylistProfiles().ToList();
        if (_refreshAllPlaylistsOnStartup)
        {
            return profiles;
        }

        return profiles
            .Where(profile => _refreshPlaylistOnStartupSourceKeys.Contains(profile.SourceKey))
            .ToList();
    }

    private IReadOnlyList<EpgLoadProfile> GetSelectedStartupEpgProfiles()
    {
        return _refreshAllEpgOnStartup
            ? GetEpgLoadProfilesForKeys(null)
            : GetEpgLoadProfilesForKeys(_refreshEpgOnStartupKeys);
    }

    private IReadOnlyList<EpgLoadProfile> GetEpgLoadProfilesForKeys(IReadOnlySet<string>? selectedKeys)
    {
        return GetPlaylistProfiles()
            .Select(profile =>
            {
                var urls = GetEpgUrlsForProfile(profile)
                    .Where(url => selectedKeys is null || selectedKeys.Contains(CreateEpgSelectionKey(profile, url)))
                    .ToList();
                var profileChannels = _allChannels
                    .Where(channel => string.Equals(channel.SourceKey, profile.SourceKey, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                var filterToVisibleChannels = _hiddenCategoryIds.Count > 0 && profileChannels.Count > 0;
                var visibleLookupKeys = filterToVisibleChannels
                    ? GetVisibleEpgLookupKeysForProfile(profileChannels)
                    : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                return new EpgLoadProfile(profile.SourceKey, urls, visibleLookupKeys, filterToVisibleChannels);
            })
            .Where(profile => profile.EpgUrls.Count > 0)
            .ToList();
    }

    private IReadOnlySet<string> GetVisibleEpgLookupKeysForProfile(IReadOnlyList<PlaylistItem> profileChannels)
    {
        return profileChannels
            .Where(channel => string.IsNullOrWhiteSpace(channel.CategoryId) || !_hiddenCategoryIds.Contains(channel.CategoryId))
            .SelectMany(GetEpgChannelLookupCandidates)
            .Select(NormalizeEpgLookupKey)
            .Where(candidate => candidate.Length > 0)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private static IEnumerable<string> GetEpgChannelLookupCandidates(PlaylistItem channel)
    {
        if (!string.IsNullOrWhiteSpace(channel.EpgChannelId))
        {
            yield return channel.EpgChannelId!;
        }

        foreach (var candidate in GetDerivedEpgChannelCandidates(channel.Name))
        {
            yield return candidate;
        }

        foreach (var candidate in GetDerivedEpgChannelCandidates(channel.OriginalName))
        {
            yield return candidate;
        }
    }

    private void UpdateEpgTimezoneMenuText()
    {
        var automaticOffset = GetConfiguredUtcOffsetHours(DateTime.UtcNow);
        var activeOffset = automaticOffset + _epgTimeOffsetHours;
        var location = string.IsNullOrWhiteSpace(_appTimeZoneLocation)
            ? "Denmark"
            : _appTimeZoneLocation;
        _epgTimezoneCurrentLabel.Text = _epgTimeOffsetHours == 0
            ? $"{L("Aktuel", "Current")}: {FormatUtcOffset(activeOffset)} ({location})"
            : $"{L("Aktuel", "Current")}: {FormatUtcOffset(activeOffset)} ({location}, {L("manuel justering", "manual adjustment")} {FormatUtcOffset(_epgTimeOffsetHours)})";
        UpdateClockAndDateLabels();
    }

    private void AdjustEpgTimezoneHours(int deltaHours)
    {
        _epgTimeOffsetHours += deltaHours;
        _epgCache.Clear();
        _favoriteCurrentProgramTitleCache.Clear();
        UpdateEpgTimezoneMenuText();
        SaveState();
        _ = RefreshFavoritesGridAsync();
    }

    private async Task ShowTimezoneLocationDialogAsync()
    {
        using var dialog = new Form
        {
            Text = L("Vælg tidszone", "Choose time zone"),
            StartPosition = FormStartPosition.CenterParent,
            Size = new Size(720, 520),
            MinimizeBox = false,
            MaximizeBox = false,
            FormBorderStyle = FormBorderStyle.FixedDialog
        };

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 4,
            Padding = new Padding(12)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));

        var searchBox = new TextBox { Dock = DockStyle.Fill, PlaceholderText = L("Søg tidszone", "Search time zone") };
        var timeZoneList = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false, HorizontalScrollbar = true };
        timeZoneList.DrawMode = DrawMode.OwnerDrawFixed;
        timeZoneList.ItemHeight = Math.Max(timeZoneList.ItemHeight, (int)Math.Ceiling(timeZoneList.Font.GetHeight()) + 8);
        timeZoneList.DrawItem += (_, e) => DrawTimeZoneListItem(timeZoneList, e);
        var statusLabel = new Label { Dock = DockStyle.Fill, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
        var chooseButton = new Button { Text = L("Vælg", "Choose"), AutoSize = true, DialogResult = DialogResult.None };
        var cancelButton = new Button { Text = L("Annuller", "Cancel"), AutoSize = true, DialogResult = DialogResult.Cancel };
        buttons.Controls.Add(cancelButton);
        buttons.Controls.Add(chooseButton);

        root.Controls.Add(new Label { Text = L("Søg", "Search"), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        root.Controls.Add(searchBox, 1, 0);
        root.Controls.Add(new Label { Text = L("Tidszoner", "Time zones"), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
        root.Controls.Add(timeZoneList, 1, 1);
        root.Controls.Add(statusLabel, 0, 2);
        root.SetColumnSpan(statusLabel, 2);
        root.Controls.Add(buttons, 0, 3);
        root.SetColumnSpan(buttons, 2);
        dialog.Controls.Add(root);
        dialog.AcceptButton = chooseButton;
        dialog.CancelButton = cancelButton;

        const string summerTimeLabel = "summer";
        const string winterTimeLabel = "winter";
        var systemTimeZones = TimeZoneInfo.GetSystemTimeZones()
            .OrderBy(timeZone => timeZone.BaseUtcOffset)
            .ThenBy(timeZone => timeZone.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        var timeZones = systemTimeZones
            .Select(timeZone => new TimeZoneChoice(timeZone, SummerTimeLabel: summerTimeLabel, WinterTimeLabel: winterTimeLabel))
            .Concat(GetCapitalTimeZoneChoices(systemTimeZones, summerTimeLabel, winterTimeLabel))
            .OrderBy(choice => choice.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        void RefreshTimeZoneList()
        {
            var query = searchBox.Text.Trim();
            var filteredTimeZones = string.IsNullOrWhiteSpace(query)
                ? timeZones
                : timeZones.Where(choice => choice.Matches(query)).ToList();

            timeZoneList.BeginUpdate();
            timeZoneList.Items.Clear();
            foreach (var timeZone in filteredTimeZones)
            {
                timeZoneList.Items.Add(timeZone);
            }

            timeZoneList.EndUpdate();

            var selectedCurrentTimeZone = false;
            if (!string.IsNullOrWhiteSpace(_appTimeZoneId))
            {
                var fallbackIndex = -1;
                for (var index = 0; index < timeZoneList.Items.Count; index++)
                {
                    if (timeZoneList.Items[index] is not TimeZoneChoice choice
                        || !string.Equals(choice.TimeZone.Id, _appTimeZoneId, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    fallbackIndex = fallbackIndex < 0 ? index : fallbackIndex;
                    if (!choice.MatchesSavedLocation(_appTimeZoneLocation))
                    {
                        continue;
                    }

                    timeZoneList.SelectedIndex = index;
                    selectedCurrentTimeZone = true;
                    break;
                }

                if (!selectedCurrentTimeZone && fallbackIndex >= 0)
                {
                    timeZoneList.SelectedIndex = fallbackIndex;
                    selectedCurrentTimeZone = true;
                }
            }

            if (!selectedCurrentTimeZone && timeZoneList.Items.Count > 0)
            {
                timeZoneList.SelectedIndex = 0;
            }

            statusLabel.Text = string.Format(
                CultureInfo.CurrentCulture,
                L("{0} tidszoner vist.", "{0} time zones shown."),
                timeZoneList.Items.Count);
        }

        void ChooseSelectedTimeZone()
        {
            if (timeZoneList.SelectedItem is not TimeZoneChoice selectedTimeZone)
            {
                statusLabel.Text = L("Vælg en tidszone fra listen.", "Choose a time zone from the list.");
                return;
            }

            _appTimeZoneId = selectedTimeZone.TimeZone.Id;
            _appTimeZoneLocation = selectedTimeZone.LocationName;
            _epgCache.Clear();
            _favoriteCurrentProgramTitleCache.Clear();
            UpdateEpgTimezoneMenuText();
            SaveState();
            _ = RefreshFavoritesGridAsync();
            dialog.DialogResult = DialogResult.OK;
            dialog.Close();
        }

        searchBox.TextChanged += (_, _) => RefreshTimeZoneList();
        timeZoneList.DoubleClick += (_, _) => ChooseSelectedTimeZone();
        chooseButton.Click += (_, _) => ChooseSelectedTimeZone();

        RefreshTimeZoneList();
        ApplyDialogTheme(dialog);
        ShowInMainWindowDialog(dialog);
        await Task.CompletedTask;
    }

    private void DrawTimeZoneListItem(ListBox list, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= list.Items.Count)
        {
            return;
        }

        var selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        var backColor = selected
            ? (_darkMode ? DarkAccent : LightFavoriteAccent)
            : list.BackColor;
        var foreColor = selected
            ? Color.White
            : (_darkMode ? DarkText : list.ForeColor);

        using var backBrush = new SolidBrush(backColor);
        e.Graphics.FillRectangle(backBrush, e.Bounds);
        var textBounds = new Rectangle(e.Bounds.Left + 4, e.Bounds.Top, Math.Max(1, e.Bounds.Width - 8), e.Bounds.Height);
        TextRenderer.DrawText(
            e.Graphics,
            list.Items[e.Index]?.ToString() ?? string.Empty,
            e.Font ?? list.Font,
            textBounds,
            foreColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        e.DrawFocusRectangle();
    }

    private static IEnumerable<TimeZoneChoice> GetCapitalTimeZoneChoices(IReadOnlyList<TimeZoneInfo> systemTimeZones, string summerTimeLabel, string winterTimeLabel)
    {
        var timeZonesById = systemTimeZones.ToDictionary(timeZone => timeZone.Id, StringComparer.OrdinalIgnoreCase);
        foreach (var capital in CapitalTimeZones)
        {
            if (!timeZonesById.TryGetValue(capital.TimeZoneId, out var timeZone)
                && (!TimeZoneInfo.TryConvertIanaIdToWindowsId(capital.TimeZoneId, out var windowsTimeZoneId)
                    || !timeZonesById.TryGetValue(windowsTimeZoneId, out timeZone)))
            {
                continue;
            }

            yield return new TimeZoneChoice(timeZone, capital.City, capital.Country, summerTimeLabel, winterTimeLabel);
        }
    }

    private sealed record TimeZoneChoice(
        TimeZoneInfo TimeZone,
        string? CapitalCity = null,
        string? Country = null,
        string SummerTimeLabel = "summer",
        string WinterTimeLabel = "winter")
    {
        public string DisplayName => $"{DisplayTitle}: {FormatSimpleUtcOffset(GetSummerOffsetHours(TimeZone))} ({SummerTimeLabel}), {FormatSimpleUtcOffset(TimeZone.BaseUtcOffset.TotalHours)} ({WinterTimeLabel})";

        public string LocationName => DisplayTitle;

        private string DisplayTitle => string.IsNullOrWhiteSpace(CapitalCity)
            ? GetSimpleTimeZoneName(TimeZone)
            : string.IsNullOrWhiteSpace(Country)
                ? CapitalCity
                : $"{CapitalCity}, {Country}";

        public bool MatchesSavedLocation(string? savedLocation)
        {
            return string.IsNullOrWhiteSpace(savedLocation)
                || string.Equals(LocationName, savedLocation, StringComparison.OrdinalIgnoreCase)
                || string.Equals(DisplayName, savedLocation, StringComparison.OrdinalIgnoreCase);
        }

        public bool Matches(string query)
        {
            return TimeZone.Id.Contains(query, StringComparison.CurrentCultureIgnoreCase)
                || TimeZone.DisplayName.Contains(query, StringComparison.CurrentCultureIgnoreCase)
                || TimeZone.StandardName.Contains(query, StringComparison.CurrentCultureIgnoreCase)
                || TimeZone.DaylightName.Contains(query, StringComparison.CurrentCultureIgnoreCase)
                || (!string.IsNullOrWhiteSpace(CapitalCity) && CapitalCity.Contains(query, StringComparison.CurrentCultureIgnoreCase))
                || (!string.IsNullOrWhiteSpace(Country) && Country.Contains(query, StringComparison.CurrentCultureIgnoreCase))
                || DisplayName.Contains(query, StringComparison.CurrentCultureIgnoreCase);
        }

        public override string ToString() => DisplayName;
    }

    private static string GetSimpleTimeZoneName(TimeZoneInfo timeZone)
    {
        var displayName = timeZone.DisplayName;
        var closingParenthesisIndex = displayName.IndexOf(')');
        if (closingParenthesisIndex >= 0 && closingParenthesisIndex + 1 < displayName.Length)
        {
            displayName = displayName[(closingParenthesisIndex + 1)..].Trim();
        }

        return string.IsNullOrWhiteSpace(displayName) ? timeZone.Id : displayName;
    }

    private static double GetSummerOffsetHours(TimeZoneInfo timeZone)
    {
        if (!timeZone.SupportsDaylightSavingTime)
        {
            return timeZone.BaseUtcOffset.TotalHours;
        }

        var rules = timeZone.GetAdjustmentRules();
        if (rules.Length == 0)
        {
            return timeZone.BaseUtcOffset.TotalHours;
        }

        var currentYear = DateTime.UtcNow.Year;
        var rule = rules.LastOrDefault(adjustmentRule => adjustmentRule.DateStart.Year <= currentYear && adjustmentRule.DateEnd.Year >= currentYear)
            ?? rules[^1];
        return (timeZone.BaseUtcOffset + rule.DaylightDelta).TotalHours;
    }

    private static string FormatSimpleUtcOffset(double hours)
    {
        var sign = hours >= 0 ? "+" : "-";
        var absolute = Math.Abs(hours);
        var wholeHours = (int)Math.Floor(absolute);
        var minutes = (int)Math.Round((absolute - wholeHours) * 60);
        if (minutes == 60)
        {
            wholeHours++;
            minutes = 0;
        }

        return minutes == 0
            ? $"{sign}{wholeHours} UTC"
            : $"{sign}{wholeHours}:{minutes:00} UTC";
    }

    private sealed record CapitalTimeZone(string City, string Country, string TimeZoneId);

    private static readonly CapitalTimeZone[] CapitalTimeZones =
    [
        new("Abu Dhabi", "United Arab Emirates", "Asia/Dubai"),
        new("Accra", "Ghana", "Africa/Accra"),
        new("Addis Ababa", "Ethiopia", "Africa/Addis_Ababa"),
        new("Abuja", "Nigeria", "Africa/Lagos"),
        new("Algiers", "Algeria", "Africa/Algiers"),
        new("Amman", "Jordan", "Asia/Amman"),
        new("Amsterdam", "Netherlands", "Europe/Amsterdam"),
        new("Andorra la Vella", "Andorra", "Europe/Andorra"),
        new("Ankara", "Turkey", "Europe/Istanbul"),
        new("Antananarivo", "Madagascar", "Indian/Antananarivo"),
        new("Apia", "Samoa", "Pacific/Apia"),
        new("Ashgabat", "Turkmenistan", "Asia/Ashgabat"),
        new("Asmara", "Eritrea", "Africa/Asmara"),
        new("Astana", "Kazakhstan", "Asia/Almaty"),
        new("Asunción", "Paraguay", "America/Asuncion"),
        new("Athens", "Greece", "Europe/Athens"),
        new("Baghdad", "Iraq", "Asia/Baghdad"),
        new("Baku", "Azerbaijan", "Asia/Baku"),
        new("Bamako", "Mali", "Africa/Bamako"),
        new("Bandar Seri Begawan", "Brunei", "Asia/Brunei"),
        new("Banjul", "The Gambia", "Africa/Banjul"),
        new("Basseterre", "Saint Kitts and Nevis", "America/St_Kitts"),
        new("Bangkok", "Thailand", "Asia/Bangkok"),
        new("Beijing", "China", "Asia/Shanghai"),
        new("Beirut", "Lebanon", "Asia/Beirut"),
        new("Belmopan", "Belize", "America/Belize"),
        new("Belgrade", "Serbia", "Europe/Belgrade"),
        new("Berlin", "Germany", "Europe/Berlin"),
        new("Bern", "Switzerland", "Europe/Zurich"),
        new("Bishkek", "Kyrgyzstan", "Asia/Bishkek"),
        new("Bogotá", "Colombia", "America/Bogota"),
        new("Bissau", "Guinea-Bissau", "Africa/Bissau"),
        new("Brasília", "Brazil", "America/Sao_Paulo"),
        new("Bratislava", "Slovakia", "Europe/Bratislava"),
        new("Brussels", "Belgium", "Europe/Brussels"),
        new("Bucharest", "Romania", "Europe/Bucharest"),
        new("Bridgetown", "Barbados", "America/Barbados"),
        new("Budapest", "Hungary", "Europe/Budapest"),
        new("Buenos Aires", "Argentina", "America/Argentina/Buenos_Aires"),
        new("Cairo", "Egypt", "Africa/Cairo"),
        new("Canberra", "Australia", "Australia/Sydney"),
        new("Caracas", "Venezuela", "America/Caracas"),
        new("Castries", "Saint Lucia", "America/St_Lucia"),
        new("Chișinău", "Moldova", "Europe/Chisinau"),
        new("Colombo", "Sri Lanka", "Asia/Colombo"),
        new("Copenhagen", "Denmark", "Europe/Copenhagen"),
        new("Conakry", "Guinea", "Africa/Conakry"),
        new("Dakar", "Senegal", "Africa/Dakar"),
        new("Damascus", "Syria", "Asia/Damascus"),
        new("Dhaka", "Bangladesh", "Asia/Dhaka"),
        new("Djibouti", "Djibouti", "Africa/Djibouti"),
        new("Doha", "Qatar", "Asia/Qatar"),
        new("Dodoma", "Tanzania", "Africa/Dar_es_Salaam"),
        new("Dublin", "Ireland", "Europe/Dublin"),
        new("Dushanbe", "Tajikistan", "Asia/Dushanbe"),
        new("Freetown", "Sierra Leone", "Africa/Freetown"),
        new("Funafuti", "Tuvalu", "Pacific/Funafuti"),
        new("Gaborone", "Botswana", "Africa/Gaborone"),
        new("Georgetown", "Guyana", "America/Guyana"),
        new("Gitega", "Burundi", "Africa/Bujumbura"),
        new("Guatemala City", "Guatemala", "America/Guatemala"),
        new("Hanoi", "Vietnam", "Asia/Ho_Chi_Minh"),
        new("Harare", "Zimbabwe", "Africa/Harare"),
        new("Havana", "Cuba", "America/Havana"),
        new("Helsinki", "Finland", "Europe/Helsinki"),
        new("Honiara", "Solomon Islands", "Pacific/Guadalcanal"),
        new("Islamabad", "Pakistan", "Asia/Karachi"),
        new("Jakarta", "Indonesia", "Asia/Jakarta"),
        new("Juba", "South Sudan", "Africa/Juba"),
        new("Jerusalem", "Israel", "Asia/Jerusalem"),
        new("Kabul", "Afghanistan", "Asia/Kabul"),
        new("Kampala", "Uganda", "Africa/Kampala"),
        new("Kathmandu", "Nepal", "Asia/Kathmandu"),
        new("Khartoum", "Sudan", "Africa/Khartoum"),
        new("Kingston", "Jamaica", "America/Jamaica"),
        new("Kyiv", "Ukraine", "Europe/Kyiv"),
        new("Kigali", "Rwanda", "Africa/Kigali"),
        new("Kinshasa", "Democratic Republic of the Congo", "Africa/Kinshasa"),
        new("Kingstown", "Saint Vincent and the Grenadines", "America/St_Vincent"),
        new("Kuala Lumpur", "Malaysia", "Asia/Kuala_Lumpur"),
        new("Kuwait City", "Kuwait", "Asia/Kuwait"),
        new("Lilongwe", "Malawi", "Africa/Blantyre"),
        new("La Paz", "Bolivia", "America/La_Paz"),
        new("Libreville", "Gabon", "Africa/Libreville"),
        new("Lima", "Peru", "America/Lima"),
        new("Lisbon", "Portugal", "Europe/Lisbon"),
        new("Ljubljana", "Slovenia", "Europe/Ljubljana"),
        new("London", "United Kingdom", "Europe/London"),
        new("Lomé", "Togo", "Africa/Lome"),
        new("Luanda", "Angola", "Africa/Luanda"),
        new("Lusaka", "Zambia", "Africa/Lusaka"),
        new("Luxembourg", "Luxembourg", "Europe/Luxembourg"),
        new("Madrid", "Spain", "Europe/Madrid"),
        new("Managua", "Nicaragua", "America/Managua"),
        new("Manama", "Bahrain", "Asia/Bahrain"),
        new("Manila", "Philippines", "Asia/Manila"),
        new("Malabo", "Equatorial Guinea", "Africa/Malabo"),
        new("Malé", "Maldives", "Indian/Maldives"),
        new("Maputo", "Mozambique", "Africa/Maputo"),
        new("Maseru", "Lesotho", "Africa/Maseru"),
        new("Mbabane", "Eswatini", "Africa/Mbabane"),
        new("Mexico City", "Mexico", "America/Mexico_City"),
        new("Monrovia", "Liberia", "Africa/Monrovia"),
        new("Moroni", "Comoros", "Indian/Comoro"),
        new("Minsk", "Belarus", "Europe/Minsk"),
        new("Mogadishu", "Somalia", "Africa/Mogadishu"),
        new("Monaco", "Monaco", "Europe/Monaco"),
        new("Montevideo", "Uruguay", "America/Montevideo"),
        new("Moscow", "Russia", "Europe/Moscow"),
        new("Muscat", "Oman", "Asia/Muscat"),
        new("Nairobi", "Kenya", "Africa/Nairobi"),
        new("Nassau", "Bahamas", "America/Nassau"),
        new("Naypyidaw", "Myanmar", "Asia/Yangon"),
        new("New Delhi", "India", "Asia/Kolkata"),
        new("Nicosia", "Cyprus", "Asia/Nicosia"),
        new("Niamey", "Niger", "Africa/Niamey"),
        new("N'Djamena", "Chad", "Africa/Ndjamena"),
        new("Nouakchott", "Mauritania", "Africa/Nouakchott"),
        new("Nuuk", "Greenland", "America/Nuuk"),
        new("Oslo", "Norge", "Europe/Oslo"),
        new("Ottawa", "Canada", "America/Toronto"),
        new("Ouagadougou", "Burkina Faso", "Africa/Ouagadougou"),
        new("Palikir", "Micronesia", "Pacific/Pohnpei"),
        new("Panama City", "Panama", "America/Panama"),
        new("Paramaribo", "Suriname", "America/Paramaribo"),
        new("Paris", "France", "Europe/Paris"),
        new("Phnom Penh", "Cambodia", "Asia/Phnom_Penh"),
        new("Port Moresby", "Papua New Guinea", "Pacific/Port_Moresby"),
        new("Port Vila", "Vanuatu", "Pacific/Efate"),
        new("Porto-Novo", "Benin", "Africa/Porto-Novo"),
        new("Praia", "Cabo Verde", "Atlantic/Cape_Verde"),
        new("Pristina", "Kosovo", "Europe/Belgrade"),
        new("Pyongyang", "North Korea", "Asia/Pyongyang"),
        new("Podgorica", "Montenegro", "Europe/Podgorica"),
        new("Port-au-Prince", "Haiti", "America/Port-au-Prince"),
        new("Port of Spain", "Trinidad and Tobago", "America/Port_of_Spain"),
        new("Prague", "Czechia", "Europe/Prague"),
        new("Pretoria", "South Africa", "Africa/Johannesburg"),
        new("Quito", "Ecuador", "America/Guayaquil"),
        new("Rabat", "Morocco", "Africa/Casablanca"),
        new("Reykjavík", "Iceland", "Atlantic/Reykjavik"),
        new("Roseau", "Dominica", "America/Dominica"),
        new("Riga", "Latvia", "Europe/Riga"),
        new("Riyadh", "Saudi Arabia", "Asia/Riyadh"),
        new("Rome", "Italy", "Europe/Rome"),
        new("San José", "Costa Rica", "America/Costa_Rica"),
        new("Saint George's", "Grenada", "America/Grenada"),
        new("Saint John's", "Antigua and Barbuda", "America/Antigua"),
        new("San Marino", "San Marino", "Europe/San_Marino"),
        new("San Juan", "Puerto Rico", "America/Puerto_Rico"),
        new("San Salvador", "El Salvador", "America/El_Salvador"),
        new("Santiago", "Chile", "America/Santiago"),
        new("São Tomé", "São Tomé and Príncipe", "Africa/Sao_Tome"),
        new("Santo Domingo", "Dominican Republic", "America/Santo_Domingo"),
        new("Sarajevo", "Bosnia and Herzegovina", "Europe/Sarajevo"),
        new("Seoul", "South Korea", "Asia/Seoul"),
        new("Singapore", "Singapore", "Asia/Singapore"),
        new("Skopje", "North Macedonia", "Europe/Skopje"),
        new("Sofia", "Bulgaria", "Europe/Sofia"),
        new("Stockholm", "Sweden", "Europe/Stockholm"),
        new("Suva", "Fiji", "Pacific/Fiji"),
        new("Taipei", "Taiwan", "Asia/Taipei"),
        new("Tallinn", "Estonia", "Europe/Tallinn"),
        new("Tashkent", "Uzbekistan", "Asia/Tashkent"),
        new("Tarawa", "Kiribati", "Pacific/Tarawa"),
        new("Tbilisi", "Georgia", "Asia/Tbilisi"),
        new("Tegucigalpa", "Honduras", "America/Tegucigalpa"),
        new("Tehran", "Iran", "Asia/Tehran"),
        new("Tirana", "Albania", "Europe/Tirane"),
        new("Tokyo", "Japan", "Asia/Tokyo"),
        new("Thimphu", "Bhutan", "Asia/Thimphu"),
        new("Dili", "Timor-Leste", "Asia/Dili"),
        new("Tripoli", "Libya", "Africa/Tripoli"),
        new("Tunis", "Tunisia", "Africa/Tunis"),
        new("Ulaanbaatar", "Mongolia", "Asia/Ulaanbaatar"),
        new("Nukuʻalofa", "Tonga", "Pacific/Tongatapu"),
        new("Vaduz", "Liechtenstein", "Europe/Vaduz"),
        new("Valletta", "Malta", "Europe/Malta"),
        new("Vatican City", "Vatican City", "Europe/Vatican"),
        new("Vienna", "Austria", "Europe/Vienna"),
        new("Vientiane", "Laos", "Asia/Vientiane"),
        new("Vilnius", "Lithuania", "Europe/Vilnius"),
        new("Warsaw", "Poland", "Europe/Warsaw"),
        new("Washington", "United States", "America/New_York"),
        new("Wellington", "New Zealand", "Pacific/Auckland"),
        new("Windhoek", "Namibia", "Africa/Windhoek"),
        new("Yamoussoukro", "Côte d’Ivoire", "Africa/Abidjan"),
        new("Yaoundé", "Cameroon", "Africa/Douala"),
        new("Yaren", "Nauru", "Pacific/Nauru"),
        new("Yerevan", "Armenia", "Asia/Yerevan"),
        new("Zagreb", "Croatia", "Europe/Zagreb")
    ];


    private ContextMenuStrip CreateEpgRecordingContextMenu(PlaylistItem channel, EpgEntry entry, DateTime startUtc, DateTime endUtc, string recordingKey)
    {
        var menu = CreateContextMenuStrip();
        if (_scheduledRecordings.TryGetValue(recordingKey, out var existingRecording))
        {
            if (existingRecording.HasStarted)
            {
                menu.Items.Add("Stop optagelse", null, (_, _) => StopScheduledRecording(recordingKey, entry.Title));
            }
            else
            {
                menu.Items.Add("Annuller optagelse", null, (_, _) => CancelScheduledRecording(recordingKey, entry.Title));
            }
        }
        else
        {
            var isInProgress = startUtc <= DateTime.UtcNow && endUtc > DateTime.UtcNow;
            var recordText = isInProgress ? "Optag fra nu" : "Optag udsendelse";
            menu.Items.Add(recordText, null, (_, _) => ScheduleEpgRecording(channel, entry, startUtc, endUtc, recordingKey));
        }
        return menu;
    }

    private static string CreateRecordingKey(PlaylistItem channel, EpgEntry entry, DateTime startUtc, DateTime endUtc)
    {
        return $"{channel.ItemId}|{startUtc:O}|{endUtc:O}|{entry.Title}";
    }


    internal static DialogResult ShowAppMessage(string text)
    {
        return ShowAppMessage(null, text, "Stream", MessageBoxButtons.OK, MessageBoxIcon.None);
    }

    internal static DialogResult ShowAppMessage(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
    {
        return ShowAppMessage(null, text, caption, buttons, icon);
    }

    internal static DialogResult ShowAppMessage(IWin32Window? owner, string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
    {
        using var dialog = new Form
        {
            Text = caption,
            StartPosition = owner is null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent,
            Size = new Size(540, 230),
            MinimumSize = new Size(420, 180),
            MinimizeBox = false,
            MaximizeBox = false,
            ShowIcon = false,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            BackColor = DarkSurface,
            ForeColor = DarkText
        };

        dialog.HandleCreated += (_, _) => ApplyTitleBarTheme(dialog, darkMode: true);
        ApplyTitleBarTheme(dialog, darkMode: true);

        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            ColumnCount = icon == MessageBoxIcon.None ? 1 : 2,
            RowCount = 1,
            BackColor = DarkSurface,
            ForeColor = DarkText
        };
        if (icon != MessageBoxIcon.None)
        {
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 52));
        }
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        if (icon != MessageBoxIcon.None)
        {
            content.Controls.Add(new Label
            {
                AutoSize = false,
                Dock = DockStyle.Fill,
                Text = GetMessageIconGlyph(icon),
                TextAlign = ContentAlignment.TopCenter,
                Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 28, FontStyle.Bold),
                ForeColor = GetMessageIconColor(icon),
                BackColor = DarkSurface
            }, 0, 0);
        }

        var messageLabel = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleLeft,
            Text = text,
            Font = SystemFonts.MessageBoxFont,
            BackColor = DarkSurface,
            ForeColor = DarkText
        };
        content.Controls.Add(messageLabel, icon == MessageBoxIcon.None ? 0 : 1, 0);

        var buttonHost = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8, 8, 12, 12),
            WrapContents = false,
            BackColor = DarkPanel,
            ForeColor = DarkText
        };

        Button AddButton(string buttonText, DialogResult result)
        {
            var button = new Button
            {
                Text = buttonText,
                DialogResult = result,
                AutoSize = true,
                MinimumSize = new Size(96, 32),
                BackColor = DarkInput,
                ForeColor = DarkText,
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(8, 0, 0, 0)
            };
            button.FlatAppearance.BorderColor = DarkBorder;
            buttonHost.Controls.Add(button);
            return button;
        }

        Button acceptButton;
        Button? cancelButton = null;
        switch (buttons)
        {
            case MessageBoxButtons.YesNo:
                cancelButton = AddButton("Nej", DialogResult.No);
                acceptButton = AddButton("Ja", DialogResult.Yes);
                break;
            case MessageBoxButtons.OKCancel:
                cancelButton = AddButton("Annuller", DialogResult.Cancel);
                acceptButton = AddButton("OK", DialogResult.OK);
                break;
            default:
                acceptButton = AddButton("OK", DialogResult.OK);
                break;
        }

        dialog.Controls.Add(content);
        dialog.Controls.Add(buttonHost);
        dialog.AcceptButton = acceptButton;
        dialog.CancelButton = cancelButton ?? acceptButton;

        return owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
    }

    private static string GetMessageIconGlyph(MessageBoxIcon icon)
    {
        return icon switch
        {
            MessageBoxIcon.Error => "×",
            MessageBoxIcon.Warning => "!",
            MessageBoxIcon.Question => "?",
            _ => "i"
        };
    }

    private static Color GetMessageIconColor(MessageBoxIcon icon)
    {
        return icon switch
        {
            MessageBoxIcon.Error => Color.OrangeRed,
            MessageBoxIcon.Warning => Color.Gold,
            MessageBoxIcon.Question => Color.DeepSkyBlue,
            _ => Color.LightSkyBlue
        };
    }

    private DialogResult ShowConfirmationDialog(string message, string title, MessageBoxButtons buttons)
    {
        var emphasizeCloseMessage = string.Equals(message, "Er du sikker på, at du vil lukke appen?", StringComparison.Ordinal);
        using var dialog = new Form
        {
            Text = TranslateUiText(title),
            StartPosition = FormStartPosition.CenterParent,
            Size = emphasizeCloseMessage ? new Size(560, 250) : new Size(520, 230),
            MinimizeBox = false,
            MaximizeBox = false,
            ShowIcon = false,
            FormBorderStyle = FormBorderStyle.FixedDialog
        };

        var messageLabel = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            Padding = new Padding(16),
            TextAlign = ContentAlignment.MiddleLeft,
            Text = TranslateUiText(message),
            Font = emphasizeCloseMessage
                ? new Font(SystemFonts.MessageBoxFont.FontFamily, SystemFonts.MessageBoxFont.Size * 1.5f, FontStyle.Regular)
                : SystemFonts.MessageBoxFont
        };
        var buttonHost = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 54,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8),
            WrapContents = false
        };

        Button AddButton(string text, DialogResult result)
        {
            var button = new Button
            {
                Text = text,
                DialogResult = result,
                AutoSize = true,
                MinimumSize = new Size(90, 32)
            };
            buttonHost.Controls.Add(button);
            return button;
        }

        Button acceptButton;
        Button cancelButton;
        if (buttons == MessageBoxButtons.OKCancel)
        {
            cancelButton = AddButton(L("Annuller", "Cancel"), DialogResult.Cancel);
            acceptButton = AddButton("OK", DialogResult.OK);
        }
        else
        {
            cancelButton = AddButton(L("Nej", "No"), DialogResult.No);
            acceptButton = AddButton(L("Ja", "Yes"), DialogResult.Yes);
        }

        dialog.Controls.Add(messageLabel);
        dialog.Controls.Add(buttonHost);
        dialog.AcceptButton = acceptButton;
        dialog.CancelButton = cancelButton;
        ApplyDialogTheme(dialog);
        return ShowInMainWindowDialog(dialog);
    }

    private bool ConfirmStartRecording(string title, string channelName, string startButtonText = "Start optagelse")
    {
        using var dialog = new Form
        {
            Text = "Optagelse",
            StartPosition = FormStartPosition.CenterParent,
            Size = new Size(460, 210),
            MinimizeBox = false,
            MaximizeBox = false,
            ShowIcon = false,
            FormBorderStyle = FormBorderStyle.FixedDialog
        };

        var message = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            Padding = new Padding(16),
            TextAlign = ContentAlignment.MiddleLeft,
            Text = $"{SingleRecordingPlaybackRequiredMessage}\n\nKanal: {channelName}\nUdsendelse: {title}"
        };

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 54,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8),
            WrapContents = false
        };

        var startButton = new Button
        {
            Text = startButtonText,
            DialogResult = DialogResult.OK,
            AutoSize = true,
            MinimumSize = new Size(120, 32)
        };
        var cancelButton = new Button
        {
            Text = "Annuller optagelse",
            DialogResult = DialogResult.Cancel,
            AutoSize = true,
            MinimumSize = new Size(130, 32)
        };

        buttons.Controls.Add(cancelButton);
        buttons.Controls.Add(startButton);
        dialog.Controls.Add(message);
        dialog.Controls.Add(buttons);
        dialog.AcceptButton = startButton;
        dialog.CancelButton = cancelButton;
        ApplyDialogTheme(dialog);
        return ShowInMainWindowDialog(dialog) == DialogResult.OK;
    }

    private void ShowRecordingOverlapMessage()
    {
        using var dialog = new Form
        {
            Text = "Optagelse",
            StartPosition = FormStartPosition.CenterParent,
            Size = new Size(470, 180),
            MinimizeBox = false,
            MaximizeBox = false,
            ShowIcon = false,
            FormBorderStyle = FormBorderStyle.FixedDialog
        };

        var message = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            Padding = new Padding(16),
            TextAlign = ContentAlignment.MiddleLeft,
            Text = OverlappingRecordingMessage,
            ForeColor = Color.Red
        };
        var closeButton = new Button
        {
            Text = "OK",
            DialogResult = DialogResult.OK,
            Width = 90,
            Height = 30,
            Anchor = AnchorStyles.Right | AnchorStyles.Bottom
        };
        var buttonHost = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8),
            WrapContents = false
        };
        buttonHost.Controls.Add(closeButton);
        dialog.Controls.Add(message);
        dialog.Controls.Add(buttonHost);
        dialog.AcceptButton = closeButton;
        ApplyDialogTheme(dialog);
        message.ForeColor = Color.Red;
        ShowInMainWindowDialog(dialog);
    }

    private bool HasOverlappingScheduledRecording(DateTime startUtc, DateTime endUtc, string? excludedRecordingKey = null)
    {
        foreach (var pair in _scheduledRecordings)
        {
            if (string.Equals(pair.Key, excludedRecordingKey, StringComparison.Ordinal))
            {
                continue;
            }

            var recording = pair.Value;
            if (endUtc > recording.StartUtc && startUtc < recording.EndUtc)
            {
                return true;
            }
        }

        return false;
    }

    private void ScheduleEpgRecording(PlaylistItem channel, EpgEntry entry, DateTime startUtc, DateTime endUtc, string recordingKey)
    {
        if (string.IsNullOrWhiteSpace(channel.Url))
        {
            ShowAppMessage("Kan ikke optage denne kanal.");
            return;
        }

        if (endUtc <= DateTime.UtcNow)
        {
            ShowAppMessage("Udsendelsen er allerede slut.");
            return;
        }

        if (_scheduledRecordings.ContainsKey(recordingKey))
        {
            return;
        }

        if (startUtc <= DateTime.UtcNow && GetActiveRecordingCount() > 0)
        {
            ShowRecordingOverlapMessage();
            return;
        }

        if (HasOverlappingScheduledRecording(startUtc, endUtc, recordingKey))
        {
            ShowRecordingOverlapMessage();
            return;
        }

        if (!ConfirmStartRecording(entry.Title, channel.Name, "Planlæg optagelse"))
        {
            return;
        }

        Directory.CreateDirectory(_recordingsFolderPath);
        var safeChannel = SanitizeFileName(channel.Name);
        var safeTitle = SanitizeFileName(entry.Title);
        var ext = string.IsNullOrWhiteSpace(channel.ContainerExtension) ? "ts" : channel.ContainerExtension!;
        var fileName = $"{safeChannel} - {GetEpgDisplayTime(startUtc):yyyy-MM-dd HH-mm} - {safeTitle}.{ext}";
        var outputPath = Path.Combine(_recordingsFolderPath, fileName);
        var cancellation = new CancellationTokenSource();
        var scheduledRecording = new ScheduledRecording(cancellation, outputPath, entry.Title, channel, startUtc, endUtc);
        _scheduledRecordings[recordingKey] = scheduledRecording;
        BuildEpgTimelineSafely();

        _statusLabel.Text = $"Optagelse planlagt: {entry.Title}";

        _ = Task.Run(async () =>
        {
            try
            {
                var delay = startUtc - DateTime.UtcNow;
                if (delay > TimeSpan.Zero)
                {
                    await Task.Delay(delay, cancellation.Token);
                }

                cancellation.Token.ThrowIfCancellationRequested();
                var remainingRecordingTime = endUtc - DateTime.UtcNow;
                if (remainingRecordingTime > TimeSpan.Zero)
                {
                    cancellation.CancelAfter(remainingRecordingTime);
                }

                if (GetActiveRecordingCount() > 0)
                {
                    throw new InvalidOperationException("Der er allerede en optagelse i gang.");
                }

                await InvokeOnUiThreadAsync(async () =>
                {
                    var switchedChannel = false;
                    if (_currentPlayingItem is null
                        || !string.Equals(_currentPlayingItem.Url, channel.Url, StringComparison.OrdinalIgnoreCase)
                        || !_mediaPlayer.IsPlaying)
                    {
                        await PlayItemAsync(channel);
                        switchedChannel = true;
                    }

                    ShowAppMessage(
                        switchedChannel
                            ? $"Der er skiftet til {channel.Name}, fordi optagelsen starter."
                            : $"Optagelsen starter på {channel.Name}.",
                        "Optagelse",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    scheduledRecording.HasStarted = true;
                    _statusLabel.Text = $"Optager: {entry.Title}";
                    UpdateRecordingUi();
                });

                await RecordStreamToFileAsync(channel.Url, outputPath, cancellation.Token, endUtc);

                BeginInvokeIfReady(() => _statusLabel.Text = $"Optagelse færdig: {entry.Title}");
            }
            catch (OperationCanceledException)
            {
                if (!scheduledRecording.HasStarted && File.Exists(outputPath))
                {
                    File.Delete(outputPath);
                }
                var cancelStatus = scheduledRecording.HasStarted
                    ? (scheduledRecording.StopRequested
                        ? $"Optagelse stoppet og gemt: {entry.Title}"
                        : DateTime.UtcNow >= endUtc
                            ? $"Optagelse færdig: {entry.Title}"
                            : $"Optagelse stoppet: {entry.Title}")
                    : $"Optagelse annulleret: {entry.Title}";
                BeginInvokeIfReady(() => _statusLabel.Text = cancelStatus);
            }
            catch (Exception ex)
            {
                BeginInvokeIfReady(() => ShowAppMessage($"Optagelse fejlede.\n\n{ex.Message}"));
            }
            finally
            {
                BeginInvokeIfReady(() =>
                {
                    if (_scheduledRecordings.TryGetValue(recordingKey, out var recording))
                    {
                        recording.Cancellation.Dispose();
                        _scheduledRecordings.Remove(recordingKey);
                        BuildEpgTimelineSafely();
                        UpdateRecordingUi();
                    }
                });
            }
        });
    }

    private void CancelScheduledRecording(string recordingKey, string title)
    {
        if (!_scheduledRecordings.TryGetValue(recordingKey, out var recording))
        {
            return;
        }

        recording.StopRequested = false;
        recording.Cancellation.Cancel();
        if (!recording.HasStarted)
        {
            recording.Cancellation.Dispose();
            _scheduledRecordings.Remove(recordingKey);
            BuildEpgTimelineSafely();
        }

        _statusLabel.Text = $"Annulleret optagelse: {title}";
        UpdateRecordingUi();
    }

    private void StopScheduledRecording(string recordingKey, string title)
    {
        if (!_scheduledRecordings.TryGetValue(recordingKey, out var recording))
        {
            return;
        }

        recording.StopRequested = true;
        recording.Cancellation.Cancel();
        _statusLabel.Text = $"Stopper optagelse: {title}";
        UpdateRecordingUi();
    }

    private async Task ToggleLiveRecordingAsync()
    {
        var currentLiveRecording = GetLiveRecordingForCurrentChannel();
        if (currentLiveRecording is not null)
        {
            await StopLiveRecordingAsync(currentLiveRecording);
            return;
        }

        if (TryGetRunningScheduledRecordingForCurrentChannel(out var scheduledRecordingKey, out var scheduledRecording))
        {
            StopScheduledRecording(scheduledRecordingKey, scheduledRecording.Title);
            return;
        }

        await StartLiveRecordingAsync();
    }

    private async Task StartLiveRecordingAsync()
    {
        if (_currentPlayingItem is null || string.IsNullOrWhiteSpace(_currentPlayingItem.Url))
        {
            ShowDarkInfoDialog("Optagelse", "Start en kanal før du optager.");
            return;
        }

        if (_currentPlayingItem.ItemType is not PlaylistItemType.Live and not PlaylistItemType.Favorite)
        {
            ShowDarkInfoDialog("Optagelse", "Optagelse virker kun for live-kanaler.");
            return;
        }

        if (GetActiveRecordingCount() > 0 || _scheduledRecordings.Count > 0 || !_mediaPlayer.IsPlaying)
        {
            ShowDarkInfoDialog("Optagelse", SingleRecordingPlaybackRequiredMessage);
            return;
        }

        var currentEpgEntry = GetCurrentEpgEntryForItem(_currentPlayingItem);
        var recordingTitle = string.IsNullOrWhiteSpace(currentEpgEntry?.Title)
            ? _currentPlayingItem.Name
            : currentEpgEntry.Title.Trim();
        DateTime? recordingEndUtc = null;

        if (!ConfirmStartRecording(recordingTitle, _currentPlayingItem.Name))
        {
            return;
        }

        Directory.CreateDirectory(_recordingsFolderPath);
        var ext = string.IsNullOrWhiteSpace(_currentPlayingItem.ContainerExtension) ? "ts" : _currentPlayingItem.ContainerExtension!;
        var fileName = $"{SanitizeFileName(_currentPlayingItem.Name)}_{DateTime.Now:yyyyMMdd_HHmmss}_{SanitizeFileName(recordingTitle)}.{ext}";
        var outputPath = Path.Combine(_recordingsFolderPath, fileName);
        var cancellation = new CancellationTokenSource();
        var sourceUrl = _currentPlayingItem.Url;
        LiveRecordingSession? session = null;

        var recordingTask = Task.Run(async () =>
        {
            try
            {
                if (recordingEndUtc is { } endUtc)
                {
                    var remainingRecordingTime = endUtc - DateTime.UtcNow;
                    if (remainingRecordingTime > TimeSpan.Zero)
                    {
                        cancellation.CancelAfter(remainingRecordingTime);
                    }
                }

                await RecordStreamToFileAsync(sourceUrl, outputPath, cancellation.Token, recordingEndUtc);
            }
            catch (OperationCanceledException)
            {
                // Brugerstoppet optagelse eller automatisk stop ved udsendelsens slut.
            }
            catch (Exception ex)
            {
                BeginInvokeIfReady(() =>
                {
                    _statusLabel.Text = $"Optagelse fejlede: {ex.Message}";
                });
            }
            finally
            {
                BeginInvokeIfReady(() =>
                {
                    if (session is not null && _activeLiveRecordings.Remove(session))
                    {
                        cancellation.Dispose();
                        ShowTemporaryStatus("Optagelse gemt", 5000);
                        UpdateRecordingUi();
                        BuildEpgTimelineSafely();
                    }
                });
            }
        });

        session = new LiveRecordingSession(cancellation, recordingTask, outputPath, sourceUrl, recordingTitle, recordingEndUtc, _currentPlayingItem);
        _activeLiveRecordings.Add(session);
        _statusLabel.Text = $"Optager: {recordingTitle}";
        UpdateRecordingUi();
        BuildEpgTimelineSafely();
    }


    private static async Task RecordStreamToFileAsync(string sourceUrl, string outputPath, CancellationToken cancellationToken, DateTime? endUtc)
    {
        var buffer = new byte[81920];
        await using var output = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.Read);
        while (!cancellationToken.IsCancellationRequested && (endUtc is null || DateTime.UtcNow < endUtc.Value))
        {
            try
            {
                using var client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
                using var response = await client.GetAsync(sourceUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                response.EnsureSuccessStatusCode();
                await using var input = await response.Content.ReadAsStreamAsync(cancellationToken);
                while (!cancellationToken.IsCancellationRequested && (endUtc is null || DateTime.UtcNow < endUtc.Value))
                {
                    var bytesRead = await input.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
                    if (bytesRead <= 0)
                    {
                        break;
                    }

                    await output.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
                }

                if (endUtc is null || DateTime.UtcNow >= endUtc.Value)
                {
                    break;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }

            if (endUtc is null)
            {
                break;
            }

            await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
        }
    }

    private Task StopLiveRecordingAsync(LiveRecordingSession recording, string? statusMessage = null)
    {
        if (!_activeLiveRecordings.Remove(recording))
        {
            return Task.CompletedTask;
        }

        recording.Cancellation.Cancel();
        _statusLabel.Text = "Gemmer optagelse i baggrunden...";
        UpdateRecordingUi();
        BuildEpgTimelineSafely();
        _ = CompleteLiveRecordingStopAsync(recording, statusMessage);
        return Task.CompletedTask;
    }

    private async Task CompleteLiveRecordingStopAsync(LiveRecordingSession recording, string? statusMessage)
    {
        try
        {
            await recording.RecordingTask.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Forventet ved stop.
        }
        finally
        {
            recording.Cancellation.Dispose();
        }

        BeginInvokeIfReady(() => ShowTemporaryStatus(statusMessage ?? "Optagelse gemt", 5000));
    }

    private void UpdateRecordingUi()
    {
        var currentLiveRecording = GetLiveRecordingForCurrentChannel();
        var hasCurrentScheduledRecording = TryGetRunningScheduledRecordingForCurrentChannel(out _, out _);
        var isCurrentChannelRecording = currentLiveRecording is not null || hasCurrentScheduledRecording;
        var canStartRecording = _currentPlayingItem is not null
            && !string.IsNullOrWhiteSpace(_currentPlayingItem.Url)
            && _currentPlayingItem.ItemType is PlaylistItemType.Live or PlaylistItemType.Favorite
            && currentLiveRecording is null
            && GetActiveRecordingCount() == 0
            && _scheduledRecordings.Count == 0;

        _recordButton.Text = isCurrentChannelRecording ? L("Stop optagelse", "Stop recording") : L("Optag", "Record");
        ConfigureRecordButton();
        UpdateRecordButtonIcon();
        UpdateRecordButtonContextMenuText();
        ConfigureRecordingIndicator(isCurrentChannelRecording);
        _recordButton.Enabled = isCurrentChannelRecording || canStartRecording;
        UpdateActiveRecordingsIndicator();
        RecenterPlaybackButtons();
    }

    private bool TryGetRunningScheduledRecording(out string recordingKey, out ScheduledRecording recording)
    {
        recordingKey = string.Empty;
        recording = default!;
        foreach (var pair in _scheduledRecordings)
        {
            if (!pair.Value.HasStarted)
            {
                continue;
            }

            recordingKey = pair.Key;
            recording = pair.Value;
            return true;
        }

        return false;
    }

    private bool TryGetRunningScheduledRecordingForCurrentChannel(out string recordingKey, out ScheduledRecording recording)
    {
        recordingKey = string.Empty;
        recording = default!;
        if (_currentPlayingItem is null)
        {
            return false;
        }

        foreach (var pair in _scheduledRecordings)
        {
            if (!pair.Value.HasStarted || pair.Value.Channel.ItemId != _currentPlayingItem.ItemId)
            {
                continue;
            }

            recordingKey = pair.Key;
            recording = pair.Value;
            return true;
        }

        return false;
    }

    private LiveRecordingSession? GetLiveRecordingForCurrentChannel()
    {
        if (_currentPlayingItem is null)
        {
            return null;
        }

        return _activeLiveRecordings.FirstOrDefault(recording =>
            string.Equals(recording.SourceUrl, _currentPlayingItem.Url, StringComparison.OrdinalIgnoreCase));
    }

    private int GetActiveRecordingCount() => _activeLiveRecordings.Count + _scheduledRecordings.Values.Count(x => x.HasStarted);

    private void UpdateActiveRecordingsIndicator()
    {
        var hasActiveRecordings = GetActiveRecordingCount() > 0;
        _activeRecordingsStatusPanel.Visible = hasActiveRecordings;
    }


    private List<ActiveRecordingListItem> GetActiveRecordingListItems()
    {
        var items = new List<ActiveRecordingListItem>();
        items.AddRange(_activeLiveRecordings.Select(recording => new ActiveRecordingListItem(
            $"Kontrollinje: {recording.Title} ({recording.Channel.Name})",
            recording.Channel,
            () => _ = StopLiveRecordingAsync(recording))));

        items.AddRange(_scheduledRecordings
            .Where(pair => pair.Value.HasStarted)
            .Select(pair => new ActiveRecordingListItem(
                $"TV-Guide: {pair.Value.Title} ({pair.Value.Channel.Name})",
                pair.Value.Channel,
                () => StopScheduledRecording(pair.Key, pair.Value.Title))));

        return items;
    }

    private void ShowActiveRecordingsDialog()
    {
        if (GetActiveRecordingCount() == 0)
        {
            ShowDarkInfoDialog("Optagelse", "Der er ingen igangværende optagelser.");
            return;
        }

        var result = ShowDarkTwoOptionDialog(
            "Optagelse i gang",
            "Der er en optagelse i gang.",
            "Stop optagelse",
            "Fortsæt optagelse");
        if (result == DialogResult.OK)
        {
            StopAllActiveRecordings("Optagelse stoppet.");
        }
    }

    private void StopAllActiveRecordings(string statusMessage)
    {
        foreach (var recording in _activeLiveRecordings.ToArray())
        {
            _ = StopLiveRecordingAsync(recording, statusMessage);
        }

        foreach (var pair in _scheduledRecordings.Where(pair => pair.Value.HasStarted).ToList())
        {
            StopScheduledRecording(pair.Key, pair.Value.Title);
        }

        UpdateRecordingUi();
    }

    private void ShowDarkInfoDialog(string title, string message)
    {
        _ = ShowDarkTwoOptionDialog(title, message, "OK", string.Empty, showSecondaryButton: false);
    }

    private DialogResult ShowDarkTwoOptionDialog(string title, string message, string primaryText, string secondaryText, bool showSecondaryButton = true)
    {
        using var dialog = new Form
        {
            Text = title,
            StartPosition = FormStartPosition.CenterParent,
            Size = new Size(440, 170),
            MinimizeBox = false,
            MaximizeBox = false,
            ShowIcon = false,
            FormBorderStyle = FormBorderStyle.FixedDialog
        };

        var messageLabel = new Label
        {
            Dock = DockStyle.Fill,
            Text = message,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 10, 16, 10),
            AutoEllipsis = false
        };
        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 54,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8),
            WrapContents = false
        };
        var primaryButton = new Button { Text = primaryText, Width = 130, Height = 32, DialogResult = DialogResult.OK };
        var secondaryButton = new Button { Text = secondaryText, Width = 150, Height = 32, DialogResult = DialogResult.Cancel, Visible = showSecondaryButton };

        buttons.Controls.Add(primaryButton);
        if (showSecondaryButton)
        {
            buttons.Controls.Add(secondaryButton);
        }

        dialog.Controls.Add(messageLabel);
        dialog.Controls.Add(buttons);
        dialog.AcceptButton = primaryButton;
        dialog.CancelButton = showSecondaryButton ? secondaryButton : primaryButton;
        ApplyDialogTheme(dialog);
        return ShowInMainWindowDialog(dialog);
    }

    private List<ScheduledRecordingListItem> GetScheduledRecordingListItems()
    {
        return _scheduledRecordings
            .OrderBy(pair => pair.Value.StartUtc)
            .Select(pair => new ScheduledRecordingListItem(pair.Key, pair.Value, GetEpgDisplayTime(pair.Value.StartUtc), GetEpgDisplayTime(pair.Value.EndUtc)))
            .ToList();
    }

    private void ShowScheduledRecordingsDialog()
    {
        using var dialog = new Form
        {
            Text = "Planlagte optagelser",
            StartPosition = FormStartPosition.CenterParent,
            Size = new Size(660, 380),
            MinimizeBox = false,
            MaximizeBox = false,
            ShowIcon = false
        };

        var list = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false };
        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 44,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8),
            WrapContents = false
        };
        var closeButton = new Button { Text = "Luk", Width = 90, Height = 28 };
        var cancelButton = new Button { Text = "Annuller optagelse", Width = 135, Height = 28 };
        var goToButton = new Button { Text = "Gå til kanal", Width = 110, Height = 28 };

        void RefreshList()
        {
            list.Items.Clear();
            foreach (var item in GetScheduledRecordingListItems())
            {
                list.Items.Add(item);
            }

            var hasSelection = list.Items.Count > 0;
            if (hasSelection)
            {
                list.SelectedIndex = 0;
            }

            cancelButton.Enabled = hasSelection;
            goToButton.Enabled = hasSelection;
        }

        closeButton.Click += (_, _) => dialog.Close();
        cancelButton.Click += (_, _) =>
        {
            if (list.SelectedItem is not ScheduledRecordingListItem selected)
            {
                return;
            }

            if (selected.Recording.HasStarted)
            {
                StopScheduledRecording(selected.Key, selected.Recording.Title);
            }
            else
            {
                CancelScheduledRecording(selected.Key, selected.Recording.Title);
            }
            RefreshList();
        };
        goToButton.Click += async (_, _) =>
        {
            if (list.SelectedItem is not ScheduledRecordingListItem selected)
            {
                return;
            }

            await PlayItemAsync(selected.Recording.Channel);
            dialog.Close();
        };

        buttons.Controls.Add(closeButton);
        buttons.Controls.Add(cancelButton);
        buttons.Controls.Add(goToButton);
        dialog.Controls.Add(list);
        dialog.Controls.Add(buttons);
        ApplyDialogTheme(dialog);
        RefreshList();

        if (list.Items.Count == 0)
        {
            list.Items.Add("Der er ingen planlagte optagelser.");
            cancelButton.Enabled = false;
            goToButton.Enabled = false;
        }

        ShowInMainWindowDialog(dialog);
    }

    private void UpdatePlaybackControlVisibility()
    {
        if (IsLocalPictureModeActive())
        {
            _subtitleButton.Visible = false;
            _audioButton.Visible = false;
            return;
        }

        _subtitleButton.Visible = true;
        _audioButton.Visible = true;
        _subtitleButton.Enabled = _mediaPlayer.IsPlaying;
        _audioButton.Enabled = _mediaPlayer.IsPlaying && _audioTracks.Count > 1;
    }

    private void ShowTemporaryStatus(string message, int milliseconds)
    {
        ShowTemporaryStatus(message, milliseconds, null);
    }

    private void ShowTemporaryStatus(string message, int milliseconds, Color? color)
    {
        _statusMessageToken++;
        var token = _statusMessageToken;
        SetStatusLabelPlainText(message, color);
        _statusResetTimer.Stop();
        _statusResetTimer.Interval = Math.Max(250, milliseconds);
        _statusResetTimer.Tick -= HandleStatusResetTimerTick;
        _statusResetTimer.Tick += HandleStatusResetTimerTick;
        _statusResetToken = token;
        _statusResetTimer.Start();
    }

    private void HandleStatusResetTimerTick(object? sender, EventArgs e)
    {
        _statusResetTimer.Stop();
        if (_statusResetToken != _statusMessageToken)
        {
            return;
        }

        RestorePlaybackStatus();
    }

    private void HandleStatusLabelTextChanged()
    {
        if (_suppressStatusTextChanged)
        {
            return;
        }

        var text = _statusLabel.Text ?? string.Empty;
        if ((_currentPlayingItem is not null && _mediaPlayer.IsPlaying)
            && (text.StartsWith("Afspiller nu:", StringComparison.OrdinalIgnoreCase)
            || text.StartsWith("Nu afspilles:", StringComparison.OrdinalIgnoreCase)
            || text.StartsWith("Afspiller:", StringComparison.OrdinalIgnoreCase)
            || text.StartsWith("Caster til:", StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        _statusMessageToken++;
        _statusResetToken = _statusMessageToken;
        _statusResetTimer.Stop();
        _statusResetTimer.Interval = 5000;
        _statusResetTimer.Tick -= HandleStatusResetTimerTick;
        _statusResetTimer.Tick += HandleStatusResetTimerTick;
        _statusResetTimer.Start();
    }

    private void SetStatusLabelPlainText(string text)
    {
        SetStatusLabelPlainText(text, null);
    }

    private void SetStatusLabelSuccessText(string text)
    {
        var successColor = Color.FromArgb(76, 175, 80);
        if (InvokeRequired)
        {
            BeginInvokeIfReady(() => ShowTemporaryStatus(text, 5000, successColor));
            return;
        }

        ShowTemporaryStatus(text, 5000, successColor);
    }

    private void SetStatusLabelPlainText(string text, Color? color)
    {
        _suppressStatusTextChanged = true;
        try
        {
            var statusText = NormalizeStatusMessage(text);
            _statusLabel.Clear();
            _statusLabel.SelectionColor = color ?? _statusLabel.ForeColor;
            _statusLabel.SelectionFont = _statusLabel.Font;
            _statusLabel.AppendText(TranslateUiText(statusText));
            _statusLabel.SelectionStart = 0;
            _statusLabel.SelectionLength = 0;
        }
        finally
        {
            _suppressStatusTextChanged = false;
        }
    }

    private static string NormalizeStatusMessage(string text)
    {
        var trimmed = text.TrimEnd();
        if (trimmed.EndsWith("...", StringComparison.Ordinal) || trimmed.EndsWith("…", StringComparison.Ordinal))
        {
            return text;
        }

        if (trimmed.EndsWith(".", StringComparison.Ordinal))
        {
            var trailingWhitespace = text[trimmed.Length..];
            return trimmed.TrimEnd('.') + trailingWhitespace;
        }

        return text;
    }

    private void ClearStatusLabelSelection()
    {
        if (_suppressStatusTextChanged)
        {
            return;
        }

        if (_statusLabel.SelectionLength == 0 && _statusLabel.SelectionStart == 0)
        {
            return;
        }

        _statusLabel.SelectionStart = 0;
        _statusLabel.SelectionLength = 0;
    }

    private void RestorePlaybackStatus()
    {
        if (_mediaPlayer.IsPlaying && _currentPlayingItem is not null)
        {
            if (!string.IsNullOrWhiteSpace(_activeRendererName))
            {
                SetStatusLabelPlainText($"Caster til: {_activeRendererName}");
                return;
            }

            SetNowPlayingStatus(_currentPlayingItem);
            return;
        }

        SetStatusLabelPlainText("Klar");
    }

    private void SetNowPlayingStatus(PlaylistItem item)
    {
        if (item.ItemType is not PlaylistItemType.Live and not PlaylistItemType.Favorite)
        {
            SetNowPlayingStatusText(item.Name);
            return;
        }

        var epgEntry = GetCurrentEpgEntryForItem(item);
        if (epgEntry is null || string.IsNullOrWhiteSpace(epgEntry.Title))
        {
            SetNowPlayingStatusText(item.Name);
            return;
        }

        var suffix = IsEnglish ? $" on {item.Name}" : $" på {item.Name}";
        SetNowPlayingStatusText(epgEntry.Title.Trim(), suffix);
    }

    private void SetNowPlayingStatusText(string italicText, string regularSuffix = "")
    {
        _statusMessageToken++;
        _statusResetToken = _statusMessageToken;
        _statusResetTimer.Stop();
        _suppressStatusTextChanged = true;
        _statusLabel.SuspendLayout();
        try
        {
            _statusLabel.Clear();
            _statusLabel.RightToLeft = RightToLeft.No;
            _statusLabel.SelectionAlignment = HorizontalAlignment.Left;
            _statusLabel.SelectionColor = Color.White;
            _statusLabel.SelectionFont = _statusLabel.Font;
            _statusLabel.Text = $"{L("Afspiller nu: ", "Now playing: ")}{italicText.Trim()}{regularSuffix}";
            _statusLabel.SelectionStart = 0;
            _statusLabel.SelectionLength = 0;
        }
        finally
        {
            _statusLabel.ResumeLayout();
            _statusLabel.Select(0, 0);
            _statusLabel.ScrollToCaret();
            if (_statusLabel.IsHandleCreated)
            {
                HideCaret(_statusLabel.Handle);
            }
            _suppressStatusTextChanged = false;
        }
    }

    private EpgEntry? GetCurrentEpgEntryForItem(PlaylistItem item)
    {
        var channelId = ResolveEpgChannelId(item);
        if (string.IsNullOrWhiteSpace(channelId)
            || !_epgEntriesByChannel.TryGetValue(channelId, out var entries)
            || entries.Count == 0)
        {
            return null;
        }

        var now = GetCurrentEpgTime();
        return entries.FirstOrDefault(entry => GetEpgDisplayTime(entry.StartUtc) <= now && GetEpgDisplayTime(entry.EndUtc) > now);
    }

    private void RestartCurrentLivePlayback()
    {
        if (_currentPlayingItem is null || string.IsNullOrWhiteSpace(_currentPlayingItem.Url))
        {
            return;
        }

        if (_currentPlayingItem.ItemType is not PlaylistItemType.Live and not PlaylistItemType.Favorite)
        {
            return;
        }

        try
        {
            using var media = CreatePlaybackMedia(_currentPlayingItem.Url, _currentPlayingItem.Name);
            ConfigureVideoFitMode();
            _livePlaybackBehindLiveEdge = false;
            _mutedForInstantPause = false;
            _mediaPlayer.Play(media);
            ApplyVolumeState();
            UpdateSeeLiveButtonVisibility();
            RestorePlaybackStatus();
        }
        catch
        {
            // Ignorer fejl; afspilning håndteres normalt af brugeren.
        }
    }

    private void ApplyTheme()
    {
        ConfigureNativeDarkModeSupport();
        var back = _darkMode ? DarkSurface : SystemColors.Control;
        var fore = _darkMode ? DarkText : SystemColors.ControlText;

        BackColor = back;
        ForeColor = fore;
        ApplyTitleBarTheme();
        ApplyThemeRecursive(this, back, fore);
        _searchLabel.BackColor = back;
        _searchLabel.ForeColor = Color.White;
        _searchLabel.BringToFront();
        _menu.BackColor = back;
        _menu.ForeColor = fore;
        _menu.Renderer = new AppMenuRenderer(_settingsMenu, darkMode: true);
        _settingsMenu.DropDown.BackColor = DarkPanel;
        _settingsMenu.DropDown.ForeColor = DarkText;
        StyleMenuItems(_settingsMenu.DropDownItems, DarkText, dark: true);
        ApplyDeveloperCreditTextColor();
        ApplyDestructiveSettingsMenuTextColors();
        ConfigureMenuHoverColors(_settingsMenu.DropDownItems, forceDark: true);
        ApplyContextMenuTheme(_notifyIconMenu);

        _favoritesGrid.EnableHeadersVisualStyles = false;
        _favoritesGrid.BackgroundColor = _darkMode ? DarkSurface : SystemColors.Control;
        _favoritesGrid.GridColor = _darkMode ? DarkBorder : Color.Gainsboro;
        _favoritesGrid.ColumnHeadersDefaultCellStyle.BackColor = _darkMode ? DarkInput : SystemColors.Control;
        _favoritesGrid.ColumnHeadersDefaultCellStyle.ForeColor = fore;
        _favoritesGrid.DefaultCellStyle.BackColor = _darkMode ? DarkSurface : SystemColors.Control;
        _favoritesGrid.DefaultCellStyle.ForeColor = fore;
        _favoritesGrid.DefaultCellStyle.SelectionBackColor = GetFavoriteSelectionBackColor();
        _favoritesGrid.DefaultCellStyle.SelectionForeColor = Color.White;
        UpdateTabButtonStates();
    }

    private void ApplyTitleBarTheme()
    {
        ApplyTitleBarTheme(this);
    }

    private void ApplyTitleBarTheme(Form form)
    {
        ApplyTitleBarTheme(form, _darkMode);
    }

    private static void ApplyTitleBarTheme(Form form, bool darkMode)
    {
        if (!form.IsHandleCreated)
        {
            return;
        }

        var useDarkTitleBar = darkMode ? 1 : 0;
        _ = DwmSetWindowAttribute(form.Handle, DwmwaUseImmersiveDarkMode, ref useDarkTitleBar, sizeof(int));
    }

    private void ConfigureNativeDarkModeSupport()
    {
        try
        {
            _ = SetPreferredAppMode(PreferredAppMode.ForceDark);
            FlushMenuThemes();
        }
        catch
        {
            // Older Windows builds may not expose the undocumented dark-mode helpers.
        }
    }

    private void ApplyNativeScrollBarTheme(Control control)
    {
        ApplyNativeScrollBarTheme(control, darkMode: true);
    }

    private void ApplyNativeScrollBarTheme(Control control, bool darkMode)
    {
        if (!control.IsHandleCreated)
        {
            if (darkMode)
            {
                control.HandleCreated += (_, _) => ApplyNativeScrollBarTheme(control, darkMode: true);
            }
            else
            {
                control.HandleCreated -= ApplyNativeScrollBarThemeOnHandleCreated;
                control.HandleCreated += ApplyNativeScrollBarThemeOnHandleCreated;
            }
            return;
        }

        try
        {
            if (darkMode)
            {
                ApplyDarkNativeWindowTheme(control.Handle);
            }
            else
            {
                _ = AllowDarkModeForWindow(control.Handle, false);
                _ = SetWindowTheme(control.Handle, null, null);
            }
        }
        catch
        {
            // Native scrollbar theming is best-effort and may vary by Windows version.
        }

        if (control is ScrollBar scrollBar)
        {
            scrollBar.BackColor = darkMode ? DarkInput : SystemColors.Control;
            scrollBar.ForeColor = darkMode ? DarkText : SystemColors.ControlText;
        }
    }

    private static void ApplyDarkNativeWindowTheme(IntPtr handle)
    {
        if (handle == IntPtr.Zero)
        {
            return;
        }

        try
        {
            _ = AllowDarkModeForWindow(handle, true);
            _ = SetWindowTheme(handle, "DarkMode_Explorer", null);
        }
        catch
        {
            // Native dark theming is best-effort and may vary by Windows version.
        }
    }

    private void ApplyNativeScrollBarThemeOnHandleCreated(object? sender, EventArgs e)
    {
        if (sender is Control control)
        {
            ApplyNativeScrollBarTheme(control);
        }
    }

    private void ApplyDialogTheme(Form dialog)
    {
        const bool dialogDarkMode = true;
        var back = DarkSurface;
        var fore = DarkText;

        if (!string.IsNullOrEmpty(dialog.Text))
        {
            dialog.Text = TranslateUiText(dialog.Text);
        }

        dialog.BackColor = back;
        dialog.ForeColor = fore;
        dialog.HandleCreated += (_, _) => ApplyTitleBarTheme(dialog, dialogDarkMode);
        ApplyTitleBarTheme(dialog, dialogDarkMode);
        ApplyNativeScrollBarTheme(dialog, dialogDarkMode);
        ApplyLanguageRecursive(dialog);
        ApplyThemeRecursive(dialog, back, fore, forceDark: dialogDarkMode);
        ApplyContextMenuThemesRecursive(dialog);
    }

    private void ApplyDynamicDialogContentTheme(Control content)
    {
        content.BackColor = DarkSurface;
        content.ForeColor = DarkText;
        ApplyNativeScrollBarTheme(content, darkMode: true);
        ApplyLanguageRecursive(content);
        ApplyThemeRecursive(content, DarkSurface, DarkText, forceDark: true);
        ApplyContextMenuThemesRecursive(content);
    }

    private void ApplyContextMenuThemesRecursive(Control parent)
    {
        if (parent.ContextMenuStrip is not null)
        {
            ApplyContextMenuTheme(parent.ContextMenuStrip);
        }

        foreach (Control child in parent.Controls)
        {
            ApplyContextMenuThemesRecursive(child);
        }
    }

    private ContextMenuStrip CreateContextMenuStrip()
    {
        var menu = new ContextMenuStrip();
        RegisterContextMenuTheme(menu);
        return menu;
    }

    private void RegisterContextMenuTheme(ContextMenuStrip menu)
    {
        if (_registeredContextMenus.Add(menu))
        {
            menu.Opening += (_, _) => ApplyContextMenuTheme(menu);
        }

        ApplyContextMenuTheme(menu);
    }

    private void ApplyContextMenuTheme(ContextMenuStrip menu)
    {
        menu.BackColor = DarkPanel;
        menu.ForeColor = DarkText;
        menu.Renderer = new DarkContextMenuRenderer();
        StyleMenuItems(menu.Items, DarkText, dark: true);
        ConfigureMenuHoverColors(menu.Items, forceDark: true);
    }

    private static void StyleMenuItems(ToolStripItemCollection items, Color fore, bool dark)
    {
        foreach (ToolStripItem item in items)
        {
            if (IsDestructiveSettingsMenuItem(item))
            {
                continue;
            }

            item.ForeColor = dark ? DarkText : fore;
            if (item is ToolStripMenuItem menuItem && menuItem.DropDownItems.Count > 0)
            {
                StyleMenuItems(menuItem.DropDownItems, fore, dark);
            }
        }
    }

    private void ApplyDestructiveSettingsMenuTextColors()
    {
        _clearCacheButton.ForeColor = Color.Orange;
        _resetAppButton.ForeColor = Color.Red;
    }

    private static bool IsDestructiveSettingsMenuItem(ToolStripItem item)
    {
        return item.Text is "Ryd cache" or "Clear cache" or "Nulstil app" or "Reset app";
    }

    private void ConfigureMenuHoverColors(ToolStripItemCollection items, bool forceDark = false)
    {
        foreach (ToolStripItem item in items)
        {
            if (item.Tag as string != "hover-bound")
            {
                item.MouseEnter += (_, _) =>
                {
                    if (IsDestructiveSettingsMenuItem(item))
                    {
                        return;
                    }

                    if (forceDark || _darkMode)
                    {
                        item.ForeColor = DarkText;
                    }
                };
                item.MouseLeave += (_, _) =>
                {
                    if (IsDestructiveSettingsMenuItem(item))
                    {
                        ApplyDestructiveSettingsMenuTextColors();
                        return;
                    }

                    if (forceDark || _darkMode)
                    {
                        item.ForeColor = DarkText;
                    }
                    else
                    {
                        item.ForeColor = SystemColors.ControlText;
                    }
                };
                item.Tag = "hover-bound";
            }

            if (item is ToolStripMenuItem menuItem && menuItem.DropDownItems.Count > 0)
            {
                ConfigureMenuHoverColors(menuItem.DropDownItems, forceDark);
            }
        }
    }

    private string? NormalizeCachedEpgKeyForCurrentProfiles(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        if (TrySplitScopedEpgKey(key, out _, out _))
        {
            return key;
        }

        var profiles = GetPlaylistProfiles();
        return profiles.Count == 1
            ? CreateScopedEpgKey(profiles[0].SourceKey, key)
            : null;
    }

    private string? NormalizeCachedEpgAliasValueForCurrentProfiles(string aliasKey, string aliasValue)
    {
        if (string.IsNullOrWhiteSpace(aliasValue))
        {
            return null;
        }

        if (TrySplitScopedEpgKey(aliasValue, out _, out _))
        {
            return aliasValue;
        }

        if (TrySplitScopedEpgKey(aliasKey, out var sourceKey, out _))
        {
            return CreateScopedEpgKey(sourceKey, aliasValue);
        }

        var profiles = GetPlaylistProfiles();
        return profiles.Count == 1
            ? CreateScopedEpgKey(profiles[0].SourceKey, aliasValue)
            : null;
    }

    private void LoadState()
    {
        _isLoadingState = true;
        try
        {
            if (!File.Exists(_stateFilePath))
            {
                return;
            }

            var json = File.ReadAllText(_stateFilePath);
            var state = JsonSerializer.Deserialize<AppState>(json);
            if (state is null)
            {
                return;
            }

            _simpleMode = false;
            _darkMode = state.DarkMode;
            _startupTab = string.IsNullOrWhiteSpace(state.StartupTab) ? "Favoritter" : state.StartupTab;
            _startupFavoritesSubTab = string.IsNullOrWhiteSpace(state.StartupFavoritesSubTab) ? "Kanaler" : state.StartupFavoritesSubTab;
            _favoritesSubTab = string.IsNullOrWhiteSpace(state.FavoritesSubTab) ? "Kanaler" : state.FavoritesSubTab;
            _epgTimeOffsetHours = NormalizeSavedEpgTimeOffsetHours(state.EpgTimeOffsetHours, state.EpgTimeOffsetIsManual);
            _appTimeZoneId = string.IsNullOrWhiteSpace(state.AppTimeZoneId) ? null : state.AppTimeZoneId;
            _appTimeZoneLocation = string.IsNullOrWhiteSpace(state.AppTimeZoneLocation) ? null : state.AppTimeZoneLocation;
            _epgEnabled = false;
            _showCurrentProgramInFavorites = state.ShowCurrentProgramInFavorites ?? true;
            _compactFavoritesView = state.CompactFavoritesView;
            _compactFavoritesViewButton.Checked = _compactFavoritesView;
            _autoPlayNextEpisode = state.AutoPlayNextEpisode ?? true;
            _autoPlayNextEpisodeButton.Checked = _autoPlayNextEpisode;
            _defaultChannelSubtitle = state.DefaultChannelSubtitle ?? "Ingen";
            _defaultMovieSubtitle = state.DefaultMovieSubtitle ?? "Dansk";
            _defaultSeriesSubtitle = state.DefaultSeriesSubtitle ?? "Dansk";
            _defaultMovieAudio = state.DefaultMovieAudio ?? "Dansk";
            _defaultSeriesAudio = state.DefaultSeriesAudio ?? "Dansk";
            BuildDefaultTrackMenus();
            _appLanguage = string.Equals(state.Language, "English", StringComparison.OrdinalIgnoreCase)
                ? AppLanguage.English
                : AppLanguage.Danish;
            _tvGuideSources.Clear();
            if (state.TvGuideSources is not null)
            {
                foreach (var source in state.TvGuideSources)
                {
                    IEnumerable<string> sourceUrls = source.Urls is { Count: > 0 }
                        ? source.Urls
                        : string.IsNullOrWhiteSpace(source.Url) ? Array.Empty<string>() : new[] { source.Url! };
                    var urls = sourceUrls
                        .Where(url => !string.IsNullOrWhiteSpace(url))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();
                    if (urls.Count > 0)
                    {
                        _tvGuideSources.Add(new TvGuideSource(string.IsNullOrWhiteSpace(source.Name) ? GetShortDisplayUrl(urls[0]) : source.Name!, urls));
                    }
                }
            }
            _showChannelsTab = state.ShowChannelsTab;
            _showMoviesTab = state.ShowMoviesTab;
            _showSeriesTab = state.ShowSeriesTab;
            _hideTabsShowFavoritesOnly = state.HideTabsShowFavoritesOnly;
            _localVideosEnabled = state.LocalVideosEnabled && !string.IsNullOrWhiteSpace(state.LocalVideosFolderPath);
            _localVideosFolderPath = state.LocalVideosFolderPath;
            _localPicturesEnabled = false;
            _localPicturesFolderPath = null;
            _suppressLocalVideosToggle = true;
            _localVideosEnableButton.Checked = _localVideosEnabled;
            _suppressLocalVideosToggle = false;
            _hideChannelLogos = state.HideChannelLogos;
            _hideChannelLogosButton.Checked = _hideChannelLogos;
            _showLogoScreen = state.ShowLogoScreen ?? true;
            _showLogoScreenButton.Checked = _showLogoScreen;
            _activeChannelFavoriteList = Math.Clamp(state.ActiveChannelFavoriteList, 1, 3);
            _simpleTabs = true;
            _simpleTabsButton.Checked = true;
            _sidebarHidden = state.SidebarHidden;
            ApplySavedSidebarUtilityButtons(state);
            if (_sidebarNav.RowStyles.Count > 8)
            {
                LayoutSidebarUtilityButtons();
            }
            _bufferSizePreset = state.BufferSizePreset;
            _recordingsFolderPath = string.IsNullOrWhiteSpace(state.RecordingsFolderPath)
                ? _recordingsFolderPath
                : state.RecordingsFolderPath;
            _showStartupSplash = state.ShowStartupSplash;
            _showAppBanner = state.ShowAppBanner ?? true;
            _showAppBannerButton.Checked = _showAppBanner;
            _placeholderAndCreditText = state.PlaceholderAndCreditColorArgb.HasValue
                ? Color.FromArgb(state.PlaceholderAndCreditColorArgb.Value)
                : PlaceholderAndCreditText;
            ApplyPlaceholderAndCreditColor();
            _playOnStartup = state.PlayOnStartup ?? true;
            _playOnStartupButton.Checked = _playOnStartup;
            _openWithWindows = state.OpenWithWindows;
            _minimizeCloseToTray = state.MinimizeCloseToTray;
            _openMinimized = state.OpenMinimized;
            _trayOnly = state.TrayOnly;
            UpdateWindowsViewChecks();
            SyncOpenWithWindowsRegistry();
            _startupSplashImagePath = state.StartupSplashImagePath;
            _appIconIcoBase64 = state.AppIconIcoBase64;
            ApplyAppIcon();
            _appLogoPngBase64 = state.AppLogoPngBase64;
            ApplyAppLogo();
            UpdateStartupSplashModeChecks();
            _hiddenCategoryIds.Clear();
            if (state.HiddenCategoryIds is not null)
            {
                foreach (var categoryId in state.HiddenCategoryIds.Where(x => !string.IsNullOrWhiteSpace(x)))
                {
                    _hiddenCategoryIds.Add(categoryId);
                }
            }
            _hiddenMovieCategories.Clear();
            if (state.HiddenMovieCategories is not null)
            {
                foreach (var category in state.HiddenMovieCategories.Where(x => !string.IsNullOrWhiteSpace(x)))
                {
                    _hiddenMovieCategories.Add(category);
                }
            }
            _hiddenSeriesCategories.Clear();
            if (state.HiddenSeriesCategories is not null)
            {
                foreach (var category in state.HiddenSeriesCategories.Where(x => !string.IsNullOrWhiteSpace(x)))
                {
                    _hiddenSeriesCategories.Add(category);
                }
            }
            var legacyRefreshPlaylistOnStartup = state.RefreshPlaylistOnStartup ?? state.RefreshPlaylistEvery24Hours;
            _refreshAllPlaylistsOnStartup = state.RefreshAllPlaylistsOnStartup ?? legacyRefreshPlaylistOnStartup;
            _refreshPlaylistOnStartupSourceKeys.Clear();
            if (state.RefreshPlaylistOnStartupSourceKeys is not null)
            {
                foreach (var key in state.RefreshPlaylistOnStartupSourceKeys.Where(x => !string.IsNullOrWhiteSpace(x)))
                {
                    _refreshPlaylistOnStartupSourceKeys.Add(key);
                }
            }

            _refreshAllEpgOnStartup = state.RefreshAllEpgOnStartup ?? state.RefreshEpgOnStartup;
            _refreshEpgOnStartupKeys.Clear();
            if (state.RefreshEpgOnStartupKeys is not null)
            {
                foreach (var key in state.RefreshEpgOnStartupKeys.Where(x => !string.IsNullOrWhiteSpace(x)))
                {
                    _refreshEpgOnStartupKeys.Add(key);
                }
            }
            _showExpiryNotifications = state.ShowExpiryNotifications;
            UpdateBufferSizeChecks();
            UpdateStartupTabChecks();
            UpdateRecordingFolderMenuText();
            UpdateEpgTimezoneMenuText();
            UpdateFavoritesViewMode();
            _showChannelsTabButton.Checked = _showChannelsTab;
            _showMoviesTabButton.Checked = _showMoviesTab;
            _showSeriesTabButton.Checked = _showSeriesTab;
            _suppressLocalVideosToggle = true;
            _localVideosEnableButton.Checked = _localVideosEnabled;
            _suppressLocalVideosToggle = false;
            RefreshLocalVideosList();
            _hideTabsButton.Checked = _hideTabsShowFavoritesOnly;
            _toggleSidebarButton.Checked = !_sidebarNavExpanded;
            _showCurrentProgramInFavoritesButton.Checked = _showCurrentProgramInFavorites;
            _expiryNotificationButton.Checked = _showExpiryNotifications;
            ApplyTabVisibility();

            _playlistProfiles.Clear();
            if (state.Profiles is { Count: > 0 })
            {
                foreach (var profile in state.Profiles)
                {
                    _playlistProfiles.Add(CreatePlaylistProfile(profile));
                }
            }
            else if (state.ActiveProfile is not null)
            {
                _playlistProfiles.Add(CreatePlaylistProfile(state.ActiveProfile));
            }
            RemovePlaylistTvGuideLinksWithoutSavedSource();
            SyncActiveProfile();

            _favorites.Clear();
            if (state.Favorites is not null)
            {
                _favorites.AddRange(state.Favorites);
            }

            _allChannels.Clear();
            if (state.CachedChannels is not null)
            {
                _allChannels.AddRange(state.CachedChannels);
            }

            _allMovies.Clear();
            if (state.CachedMovies is not null)
            {
                _allMovies.AddRange(state.CachedMovies);
            }

            _allSeries.Clear();
            if (state.CachedSeries is not null)
            {
                _allSeries.AddRange(state.CachedSeries);
            }

            _epgEntriesByChannel.Clear();
            _epgChannelAliases.Clear();
            if (state.CachedEpgChannelAliases is not null)
            {
                foreach (var pair in state.CachedEpgChannelAliases)
                {
                    var aliasKey = NormalizeCachedEpgKeyForCurrentProfiles(pair.Key);
                    var aliasValue = aliasKey is null ? null : NormalizeCachedEpgAliasValueForCurrentProfiles(aliasKey, pair.Value);
                    if (!string.IsNullOrWhiteSpace(aliasKey) && !string.IsNullOrWhiteSpace(aliasValue))
                    {
                        _epgChannelAliases[aliasKey] = aliasValue;
                    }
                }
            }

            if (state.CachedEpgEntriesByChannel is not null)
            {
                foreach (var pair in state.CachedEpgEntriesByChannel)
                {
                    var scopedKey = NormalizeCachedEpgKeyForCurrentProfiles(pair.Key);
                    if (string.IsNullOrWhiteSpace(scopedKey))
                    {
                        continue;
                    }

                    _epgEntriesByChannel[scopedKey] = DeduplicateEpgEntries(pair.Value
                        .Where(x => !string.IsNullOrWhiteSpace(x.Title))
                        .Select(x => new EpgEntry(x.StartUtc, x.EndUtc, x.Title!)));
                }
            }

            _epgLoadedFromUrl = state.CachedEpgLoadedFromUrl;
            _lastPlayedItemFromState = state.LastPlayedItem;
            _watchedEpisodeKeys.Clear();
            if (state.WatchedEpisodeKeys is not null)
            {
                foreach (var key in state.WatchedEpisodeKeys.Where(key => !string.IsNullOrWhiteSpace(key)))
                {
                    _watchedEpisodeKeys.Add(key);
                }
            }
            _episodePlaybackPositions.Clear();
            if (state.EpisodePlaybackPositions is not null)
            {
                foreach (var pair in state.EpisodePlaybackPositions.Where(pair => !string.IsNullOrWhiteSpace(pair.Key) && pair.Value > 0))
                {
                    _episodePlaybackPositions[pair.Key] = pair.Value;
                }
            }

            _favoriteEpgOverrides.Clear();
            if (state.FavoriteEpgOverrides is not null)
            {
                foreach (var pair in state.FavoriteEpgOverrides)
                {
                    if (!string.IsNullOrWhiteSpace(pair.Value))
                    {
                        _favoriteEpgOverrides[pair.Key] = pair.Value;
                    }
                }
            }

            _favoriteChannelImages.Clear();
            ClearFavoriteChannelImageCache();
            if (state.FavoriteChannelImages is not null)
            {
                foreach (var pair in state.FavoriteChannelImages)
                {
                    if (!string.IsNullOrWhiteSpace(pair.Key) && !string.IsNullOrWhiteSpace(pair.Value?.ImagePngBase64))
                    {
                        _favoriteChannelImages[pair.Key] = pair.Value;
                    }
                }
            }

            _isLoadingState = false;
            if (_hideTabsShowFavoritesOnly)
            {
                ApplyHideTabsMode();
            }
        }
        catch
        {
            // Ignore invalid state file and continue with defaults.
        }
        finally
        {
            EnsureDefaultAppTimeZone();
            _isLoadingState = false;
        }
    }

    private void EnsureDefaultAppTimeZone()
    {
        if (!string.IsNullOrWhiteSpace(_appTimeZoneId))
        {
            if (IsCopenhagenTimeZoneId(_appTimeZoneId)
                && (string.IsNullOrWhiteSpace(_appTimeZoneLocation) || IsLegacyCopenhagenLocationName(_appTimeZoneLocation)))
            {
                _appTimeZoneLocation = "Denmark";
            }

            return;
        }

        var copenhagenTimeZone = GetCopenhagenTimeZone();
        _appTimeZoneId = copenhagenTimeZone?.Id;
        _appTimeZoneLocation = "Denmark";
    }

    private static bool IsCopenhagenTimeZoneId(string timeZoneId)
    {
        return string.Equals(timeZoneId, "Europe/Copenhagen", StringComparison.OrdinalIgnoreCase)
            || string.Equals(timeZoneId, "Romance Standard Time", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsLegacyCopenhagenLocationName(string location)
    {
        return string.Equals(location, "Copenhagen", StringComparison.OrdinalIgnoreCase)
            || string.Equals(location, "København", StringComparison.OrdinalIgnoreCase)
            || string.Equals(location, "Copenhagen, Denmark", StringComparison.OrdinalIgnoreCase);
    }

    private PlaylistProfile CreatePlaylistProfile(SavedProfile profile)
    {
        var savedTvGuideUrls = GetSavedTvGuideUrls();
        var epgUrls = new List<string>();
        if (profile.EpgUrls is { Count: > 0 })
        {
            epgUrls.AddRange(profile.EpgUrls
                .Where(url => !string.IsNullOrWhiteSpace(url) && savedTvGuideUrls.Contains(url.Trim()))
                .Select(url => url.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase));
        }
        else if (!string.IsNullOrWhiteSpace(profile.EpgUrl) && savedTvGuideUrls.Contains(profile.EpgUrl.Trim()))
        {
            epgUrls.Add(profile.EpgUrl.Trim());
        }

        return new PlaylistProfile(
            profile.Name ?? "Liste",
            profile.SourceType ?? PlaylistSourceType.Xtream,
            profile.ServerUrl ?? string.Empty,
            profile.Username ?? string.Empty,
            profile.Password ?? string.Empty,
            profile.M3uUrl ?? string.Empty,
            epgUrls,
            profile.IncludeChannels ?? true,
            profile.IncludeMovies ?? true,
            profile.IncludeSeries ?? true);
    }


    private void ApplySimpleModeUi()
    {
    }


    private void ApplyWin32SimpleModeRecursive(Control root)
    {
        root.BackgroundImage = null;
        var simpleBack = DarkSurface;
        var simplePanel = DarkPanel;
        var simpleInput = DarkInput;
        var simpleListBack = DarkInput;
        var simpleFore = Color.White;
        switch (root)
        {
            case Form form:
                form.BackColor = simpleBack;
                form.ForeColor = simpleFore;
                break;
            case Button button:
                button.Image = null;
                button.FlatStyle = FlatStyle.Flat;
                button.UseVisualStyleBackColor = false;
                button.BackColor = simpleInput;
                button.ForeColor = Color.White;
                break;
            case PictureBox pictureBox:
                pictureBox.Image = null;
                pictureBox.Visible = false;
                break;
            case ListBox listBox:
                listBox.BackColor = simpleListBack;
                listBox.ForeColor = simpleFore;
                listBox.BorderStyle = BorderStyle.None;
                listBox.HorizontalScrollbar = false;
                listBox.Font = Font;
                break;
            case RichTextBox richTextBox when ReferenceEquals(richTextBox, _statusLabel):
                richTextBox.BackColor = simplePanel;
                richTextBox.ForeColor = Color.White;
                richTextBox.BorderStyle = BorderStyle.None;
                richTextBox.Font = Font;
                break;
            case TextBoxBase textBox:
                textBox.BackColor = simpleInput;
                textBox.ForeColor = simpleFore;
                textBox.BorderStyle = ReferenceEquals(textBox, _frontSearchBox)
                    ? BorderStyle.None
                    : BorderStyle.Fixed3D;
                textBox.Font = Font;
                break;
            case DataGridView grid:
                grid.BackgroundColor = simpleListBack;
                grid.GridColor = DarkBorder;
                grid.BorderStyle = BorderStyle.Fixed3D;
                grid.DefaultCellStyle.BackColor = simpleListBack;
                grid.DefaultCellStyle.ForeColor = simpleFore;
                grid.ColumnHeadersDefaultCellStyle.BackColor = simplePanel;
                grid.ColumnHeadersDefaultCellStyle.ForeColor = simpleFore;
                grid.EnableHeadersVisualStyles = true;
                grid.ScrollBars = ScrollBars.Vertical;
                break;
            case TabControl tabControl:
                tabControl.Appearance = TabAppearance.Normal;
                tabControl.DrawMode = TabDrawMode.OwnerDrawFixed;
                tabControl.BackColor = simplePanel;
                tabControl.ForeColor = simpleFore;
                break;
            case TabPage tabPage:
                tabPage.BackColor = simplePanel;
                tabPage.ForeColor = simpleFore;
                break;
            case Panel panel when Equals(panel.Tag, CleanListFrameTag):
                panel.BackColor = DarkBorder;
                panel.ForeColor = simpleFore;
                break;
            case Panel panel when ReferenceEquals(panel, _frontSearchBoxHost):
                panel.BorderStyle = BorderStyle.Fixed3D;
                panel.BackColor = simplePanel;
                panel.ForeColor = simpleFore;
                break;
            case Panel panel when ReferenceEquals(panel, _volumePanel):
                panel.BackColor = Color.Transparent;
                panel.ForeColor = simpleFore;
                break;
            case Panel:
            case SplitContainer:
                root.BackColor = simplePanel;
                root.ForeColor = simpleFore;
                break;
            default:
                root.ForeColor = simpleFore;
                break;
        }

        foreach (Control child in root.Controls)
        {
            ApplyWin32SimpleModeRecursive(child);
        }
    }

    private void ApplySimpleModeTextButtonSizing()
    {
        foreach (var button in GetSimpleModeTextButtons())
        {
            ApplySimpleModeTextButtonSize(button);
        }
    }

    private void ApplySimpleModePlaybackButtonColors()
    {
        foreach (var button in GetSimpleModePlaybackButtons())
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            ApplyStandardPlaybackButtonColors(button);
        }
    }

    private IEnumerable<Button> GetSimpleModePlaybackButtons()
    {
        yield return _playPauseButton;
        yield return _stopPlaybackButton;
        yield return _muteButton;
        yield return _fullscreenButton;
        yield return _subtitleButton;
        yield return _audioButton;
        yield return _castButton;
        yield return _vlcButton;
        yield return _seeLiveButton;
    }

    private bool IsSimpleModePlaybackButton(Button button) => GetSimpleModePlaybackButtons().Contains(button);

    private static void ApplySimpleModeTextButtonSize(Button button)
    {
        button.ForeColor = Color.White;
        button.AutoEllipsis = false;
        var measured = TextRenderer.MeasureText(button.Text, button.Font);
        var preferredWidth = Math.Max(button.MinimumSize.Width, measured.Width + button.Padding.Horizontal + 24);
        button.MinimumSize = new Size(preferredWidth, Math.Max(button.MinimumSize.Height, 32));
        button.MaximumSize = Size.Empty;
        button.Width = Math.Max(button.Width, preferredWidth);
        CenterButtonText(button);
    }

    private IEnumerable<Button> GetSimpleModeTextButtons()
    {
        yield return _channelsTabButton;
        yield return _moviesTabButton;
        yield return _seriesTabButton;
        yield return _favoritesTabButton;
        yield return _favoriteChannelsSubTabButton;
        yield return _channelsBackButton;
        yield return _seriesBackButton;
        yield return _favoritesSeriesBackButton;
        yield return _localVideosBackButton;
        yield return _localPicturesBackButton;
        yield return _channelsPrevPageButton;
        yield return _channelsNextPageButton;
        yield return _moviesPrevPageButton;
        yield return _moviesNextPageButton;
        yield return _seriesPrevPageButton;
        yield return _seriesNextPageButton;
        yield return _favoritesPrevPageButton;
        yield return _favoritesNextPageButton;
        yield return _playPauseButton;
        yield return _stopPlaybackButton;
        yield return _muteButton;
        yield return _fullscreenButton;
        yield return _subtitleButton;
        yield return _audioButton;
        yield return _castButton;
        yield return _vlcButton;
        yield return _seeLiveButton;
    }

    private async Task ClearAppCacheAndRestartAsync()
    {
        _clearCacheButton.Enabled = false;
        _resetAppButton.Enabled = false;
        _suppressPlaybackEventsForRestart = true;
        _stopRequestedByUser = true;

        await StopPlaybackForRestartAsync(updatePlaybackUi: true);

        var result = ShowConfirmationDialog(
            "Vil du rydde appens cache og genstarte Stream?\n\nStreamingtjenester, favoritter og indstillinger bevares, men cachede kanaler, film, serier, TV-Guide-data og hentede logoer indlæses igen efter genstart.",
            "Ryd cache",
            MessageBoxButtons.YesNo);
        if (result != DialogResult.Yes)
        {
            _suppressPlaybackEventsForRestart = false;
            _stopRequestedByUser = false;
            _clearCacheButton.Enabled = true;
            _resetAppButton.Enabled = true;
            return;
        }

        ClearRuntimeCache();
        _refreshAllPlaylistsOnStartup = true;
        _refreshPlaylistOnStartupSourceKeys.Clear();
        _refreshAllEpgOnStartup = true;
        _refreshEpgOnStartupKeys.Clear();
        SaveState();
        _allowExitFromTray = true;
        RestartApplicationAfterCurrentProcessExits();
    }

    private async Task StopPlaybackForRestartAsync(bool updatePlaybackUi)
    {
        var playbackWasActive = _currentPlayingItem is not null || IsMediaPlayerPlayingForRestart();
        if (!playbackWasActive)
        {
            return;
        }

        try
        {
            StopPlaybackFromButton();
        }
        catch
        {
            // Cache-rydning/nulstilling må ikke crashe, hvis afspilleren fejler under samme stopsekvens som stop-knappen.
            SuppressLiveAutoRestart();
            _stopRequestedByUser = true;
            TryPlaybackRestartOperation(() => _mediaPlayer.Pause());
            TryPlaybackRestartOperation(() => _mediaPlayer.Stop());
            _playbackTimer.Stop();
            _currentPlayingItem = null;
        }

        await WaitForPlaybackToStopForRestartAsync();
        await Task.Delay(TimeSpan.FromSeconds(1));
        TryPlaybackRestartOperation(() => _mediaPlayer.SetRenderer(null));
        _activeRendererName = null;

        if (updatePlaybackUi)
        {
            UpdatePlayPauseButtonText();
            _progressSlider.Value = 0;
        }
    }

    private async Task WaitForPlaybackToStopForRestartAsync()
    {
        var timeout = Stopwatch.StartNew();
        while (timeout.ElapsedMilliseconds < 1500 && IsMediaPlayerPlayingForRestart())
        {
            await Task.Delay(50);
        }
    }

    private bool IsMediaPlayerPlayingForRestart()
    {
        var isPlaying = false;
        TryPlaybackRestartOperation(() => isPlaying = _mediaPlayer.IsPlaying);
        return isPlaying;
    }

    private static void TryPlaybackRestartOperation(Action action)
    {
        try
        {
            action();
        }
        catch
        {
            // Genstart/nulstilling må ikke blokeres af playback-state.
        }
    }


    private async Task ResetAppAndRestartAsync()
    {
        _clearCacheButton.Enabled = false;
        _resetAppButton.Enabled = false;
        _resettingApp = true;
        _suppressPlaybackEventsForRestart = true;
        _stopRequestedByUser = true;

        await StopPlaybackForRestartAsync(updatePlaybackUi: false);

        var result = ShowConfirmationDialog(
            "Vil du nulstille Stream helt?\n\nAlle streamingtjenester, favoritter, TV-Guide-kilder, ikoner, billeder, indstillinger og cache slettes. Appen genstarter bagefter som ved første opstart.",
            "Nulstil app",
            MessageBoxButtons.YesNo);
        if (result != DialogResult.Yes)
        {
            _resettingApp = false;
            _suppressPlaybackEventsForRestart = false;
            _stopRequestedByUser = false;
            _clearCacheButton.Enabled = true;
            _resetAppButton.Enabled = true;
            return;
        }

        _stateSaveDebounceTimer.Stop();
        _allowExitFromTray = true;
        if (!RestartApplicationAfterCurrentProcessExits("--restart --reset-app-state"))
        {
            _resettingApp = false;
            _suppressPlaybackEventsForRestart = false;
            _stopRequestedByUser = false;
            _clearCacheButton.Enabled = true;
            _resetAppButton.Enabled = true;
        }
    }

    private bool RestartApplicationAfterCurrentProcessExits(string arguments = "--restart")
    {
        var restartStarted = false;
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = Application.ExecutablePath,
                Arguments = arguments,
                UseShellExecute = false
            });
            restartStarted = true;
        }
        catch (Exception ex)
        {
            ShowAppMessage($"Stream kunne ikke genstartes automatisk.\n\n{ex.Message}", "Genstart", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        if (restartStarted)
        {
            Environment.Exit(0);
        }

        return restartStarted;
    }


    private void ClearAllUserSettingsInMemory()
    {
        _playlistProfiles.Clear();
        _activeProfile = null;
        _favorites.Clear();
        _favoriteEpgOverrides.Clear();
        _favoriteChannelImages.Clear();
        _watchedEpisodeKeys.Clear();
        _episodePlaybackPositions.Clear();
        _hiddenCategoryIds.Clear();
        _hiddenMovieCategories.Clear();
        _hiddenSeriesCategories.Clear();
        _tvGuideSources.Clear();
        foreach (var recording in _scheduledRecordings.Values)
        {
            recording.Cancellation.Cancel();
        }
        _scheduledRecordings.Clear();
        foreach (var recording in _activeLiveRecordings)
        {
            recording.Cancellation.Cancel();
        }
        _activeLiveRecordings.Clear();
        _downloadCancellationTokenSource?.Cancel();
        _downloadListEntries.Clear();
        _downloadListPanel.Controls.Clear();
        _refreshPlaylistOnStartupSourceKeys.Clear();
        _refreshEpgOnStartupKeys.Clear();
        ResetIconAndImageSettings();
        _appLanguage = AppLanguage.Danish;
        var copenhagenTimeZone = GetCopenhagenTimeZone();
        _appTimeZoneId = copenhagenTimeZone?.Id;
        _appTimeZoneLocation = "Denmark";
        _startupTab = "Favoritter";
        _startupFavoritesSubTab = "Kanaler";
        _favoritesSubTab = "Kanaler";
        _activeChannelFavoriteList = 1;
        _recordingsFolderPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Stream Optagelser");
        ResetVolumeToDefault();
    }

    private void ResetVolumeToDefault()
    {
        _isMuted = false;
        _lastNonZeroVolume = DefaultVolumePercent;
        if (_volumeSlider.Value != DefaultVolumePercent)
        {
            _volumeSlider.Value = DefaultVolumePercent;
        }

        UpdateVolumePercentLabel();
        ApplyVolumeState(unmuteWhenVolumeAboveZero: true);
    }

    private void ResetIconAndImageSettings()
    {
        _favoriteChannelImages.Clear();
        ClearFavoriteChannelImageCache();
        _appIconIcoBase64 = null;
        _appLogoPngBase64 = null;
        _startupSplashImagePath = null;
        _showStartupSplash = true;
        _showAppBanner = true;
        _placeholderAndCreditText = PlaceholderAndCreditText;
        ApplyPlaceholderAndCreditColor();
        _hideChannelLogos = false;
        _showCurrentProgramInFavorites = true;
        _autoPlayNextEpisode = true;
        _playOnStartup = true;
        _showCurrentProgramInFavoritesButton.Checked = true;
        _autoPlayNextEpisodeButton.Checked = true;
        _playOnStartupButton.Checked = true;
        _startupSplashEnabledButton.Checked = true;
        _showAppBannerButton.Checked = true;
        _hideChannelLogosButton.Checked = false;
        DisposeAppIcon();
        DisposeAppLogoImage();
        ApplyBundledBrandingAssets();
    }

    private void DeleteAppStateDirectories()
    {
        var appDataFolder = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        foreach (var folderName in new[] { "Stream", "StreetStream", "GadeStream", "GADE Streaming", "Streamy", "IPTVPlayer" })
        {
            var path = Path.Combine(appDataFolder, folderName);
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
    }

    private void ClearRuntimeCache()
    {
        _allChannels.Clear();
        _allMovies.Clear();
        _allSeries.Clear();
        _seriesProfileByUrl.Clear();
        _seriesSeasonsCache.Clear();
        _seriesEpisodesBySeason.Clear();
        _listWidthCache.Clear();
        _epgEntriesByChannel.Clear();
        _epgChannelAliases.Clear();
        _epgCache.Clear();
        _favoriteCurrentProgramTitleCache.Clear();
        _watchedEpisodeKeys.Clear();
        _episodePlaybackPositions.Clear();
        _epgLoadedFromUrl = false;
        _selectedFavoriteTimelineItem = null;
        ClearFavoriteChannelImageCache();
        ClearAllPlaylistViews();
        _favoritesGrid.Rows.Clear();
        _favoritesSimpleList.Items.Clear();
        _epgChannelRows.Controls.Clear();
        _epgProgramRows.Controls.Clear();
    }

    private static SavedProfile CreateSavedProfile(PlaylistProfile profile)
    {
        return new SavedProfile
        {
            Name = profile.Name,
            SourceType = profile.SourceType,
            ServerUrl = profile.ServerUrl,
            Username = profile.Username,
            Password = profile.Password,
            M3uUrl = profile.M3uUrl,
            EpgUrl = profile.EpgUrls.FirstOrDefault(),
            EpgUrls = profile.EpgUrls.ToList(),
            IncludeChannels = profile.IncludeChannels,
            IncludeMovies = profile.IncludeMovies,
            IncludeSeries = profile.IncludeSeries
        };
    }
    private void ApplySavedSidebarUtilityButtons(AppState state)
    {
        var validIds = new[] { SidebarUtilitySportId, SidebarUtilitySearchId, SidebarUtilityTvGuideId };
        _sidebarUtilityButtonOrder.Clear();
        if (state.SidebarUtilityButtonOrder is { Count: > 0 })
        {
            foreach (var id in state.SidebarUtilityButtonOrder.Where(id => validIds.Contains(id)))
            {
                if (!_sidebarUtilityButtonOrder.Contains(id))
                {
                    _sidebarUtilityButtonOrder.Add(id);
                }
            }
        }

        foreach (var id in validIds)
        {
            if (!_sidebarUtilityButtonOrder.Contains(id))
            {
                _sidebarUtilityButtonOrder.Add(id);
            }
        }

        _hiddenSidebarUtilityButtons.Clear();
        if (state.HiddenSidebarUtilityButtons is not null)
        {
            foreach (var id in state.HiddenSidebarUtilityButtons.Where(id => validIds.Contains(id)))
            {
                _hiddenSidebarUtilityButtons.Add(id);
            }
        }
    }

    private void SaveState()
    {
        if (_resettingApp)
        {
            return;
        }

        try
        {
            var dir = Path.GetDirectoryName(_stateFilePath);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var state = new AppState
            {
                DarkMode = _darkMode,
                StartupTab = _startupTab,
                StartupFavoritesSubTab = _startupFavoritesSubTab,
                FavoritesSubTab = _favoritesSubTab,
                ActiveChannelFavoriteList = _activeChannelFavoriteList,
                EpgTimeOffsetHours = _epgTimeOffsetHours,
                EpgTimeOffsetIsManual = _epgTimeOffsetHours != 0,
                AppTimeZoneId = _appTimeZoneId,
                AppTimeZoneLocation = _appTimeZoneLocation,
                EpgEnabled = false,
                ShowCurrentProgramInFavorites = _showCurrentProgramInFavorites,
                CompactFavoritesView = _compactFavoritesView,
                AutoPlayNextEpisode = _autoPlayNextEpisode,
                DefaultChannelSubtitle = _defaultChannelSubtitle,
                DefaultMovieSubtitle = _defaultMovieSubtitle,
                DefaultSeriesSubtitle = _defaultSeriesSubtitle,
                DefaultMovieAudio = _defaultMovieAudio,
                DefaultSeriesAudio = _defaultSeriesAudio,
                Language = _appLanguage == AppLanguage.English ? "English" : "Dansk",
                TvGuideSources = _tvGuideSources.Select(source => new SavedTvGuideSource
                {
                    Name = source.Name,
                    Urls = source.Urls.ToList()
                }).ToList(),
                ShowChannelsTab = _showChannelsTab,
                ShowMoviesTab = _showMoviesTab,
                ShowSeriesTab = _showSeriesTab,
                HideTabsShowFavoritesOnly = _hideTabsShowFavoritesOnly,
                LocalVideosEnabled = _localVideosEnabled,
                LocalVideosFolderPath = _localVideosFolderPath,
                LocalPicturesEnabled = false,
                LocalPicturesFolderPath = null,
                HideChannelLogos = _hideChannelLogos,
                SidebarHidden = _sidebarHidden,
                SidebarUtilityButtonOrder = _sidebarUtilityButtonOrder.ToList(),
                HiddenSidebarUtilityButtons = _hiddenSidebarUtilityButtons.ToList(),
                BufferSizePreset = _bufferSizePreset,
                RefreshPlaylistOnStartup = _refreshAllPlaylistsOnStartup || _refreshPlaylistOnStartupSourceKeys.Count > 0,
                RefreshPlaylistEvery24Hours = _refreshAllPlaylistsOnStartup || _refreshPlaylistOnStartupSourceKeys.Count > 0,
                RefreshAllPlaylistsOnStartup = _refreshAllPlaylistsOnStartup,
                RefreshPlaylistOnStartupSourceKeys = _refreshPlaylistOnStartupSourceKeys.ToList(),
                RefreshEpgOnStartup = _refreshAllEpgOnStartup || _refreshEpgOnStartupKeys.Count > 0,
                RefreshAllEpgOnStartup = _refreshAllEpgOnStartup,
                RefreshEpgOnStartupKeys = _refreshEpgOnStartupKeys.ToList(),
                ShowExpiryNotifications = _showExpiryNotifications,
                RecordingsFolderPath = _recordingsFolderPath,
                ShowStartupSplash = _showStartupSplash,
                ShowAppBanner = _showAppBanner,
                ShowLogoScreen = _showLogoScreen,
                SimpleTabs = true,
                PlaceholderAndCreditColorArgb = _placeholderAndCreditText.ToArgb(),
                PlayOnStartup = _playOnStartup,
                OpenWithWindows = _openWithWindows,
                MinimizeCloseToTray = _minimizeCloseToTray,
                OpenMinimized = _openMinimized,
                TrayOnly = _trayOnly,
                StartupSplashImagePath = _startupSplashImagePath,
                AppIconIcoBase64 = _appIconIcoBase64,
                AppLogoPngBase64 = _appLogoPngBase64,
                HiddenCategoryIds = _hiddenCategoryIds.ToList(),
                HiddenMovieCategories = _hiddenMovieCategories.ToList(),
                HiddenSeriesCategories = _hiddenSeriesCategories.ToList(),
                Profiles = GetPlaylistProfiles().Select(CreateSavedProfile).ToList(),
                ActiveProfile = GetPlaylistProfiles().FirstOrDefault() is { } firstProfile ? CreateSavedProfile(firstProfile) : null,
                Favorites = _favorites,
                CachedChannels = _allChannels.ToList(),
                CachedMovies = _allMovies.ToList(),
                CachedSeries = _allSeries.ToList(),
                LastPlayedItem = _currentPlayingItem ?? _lastPlayableItem,
                WatchedEpisodeKeys = _watchedEpisodeKeys.ToList(),
                EpisodePlaybackPositions = _episodePlaybackPositions.ToDictionary(pair => pair.Key, pair => pair.Value),
                CachedEpgLoadedFromUrl = _epgLoadedFromUrl,
                CachedEpgChannelAliases = _epgChannelAliases.ToDictionary(x => x.Key, x => x.Value),
                FavoriteEpgOverrides = _favoriteEpgOverrides.ToDictionary(x => x.Key, x => x.Value),
                FavoriteChannelImages = _favoriteChannelImages.ToDictionary(x => x.Key, x => x.Value),
                CachedEpgEntriesByChannel = _epgEntriesByChannel.ToDictionary(
                    pair => pair.Key,
                    pair => pair.Value
                        .Select(entry => new SavedEpgEntry
                        {
                            StartUtc = entry.StartUtc,
                            EndUtc = entry.EndUtc,
                            Title = entry.Title
                        })
                        .ToList())
            };

            var json = JsonSerializer.Serialize(state, JsonWriteOptions);
            File.WriteAllText(_stateFilePath, json);
        }
        catch
        {
            // Ignore save failures to avoid blocking app usage.
        }
    }


    private static void CenterButtonTextRecursive(Control parent)
    {
        foreach (Control control in parent.Controls)
        {
            if (control is Button button)
            {
                CenterButtonText(button);
            }

            CenterButtonTextRecursive(control);
        }
    }

    private static void CenterButtonText(Button button)
    {
        button.TextAlign = ContentAlignment.MiddleCenter;
        button.ImageAlign = ContentAlignment.MiddleCenter;
        button.AutoEllipsis = false;

        EnsureButtonTextFits(button);
    }

    private static void EnsureButtonTextFits(Button button)
    {
        if (button.AutoSize || button.Dock != DockStyle.None || string.IsNullOrWhiteSpace(button.Text))
        {
            return;
        }

        var preferred = button.GetPreferredSize(Size.Empty);
        var minimumWidth = Math.Max(button.MinimumSize.Width, preferred.Width);
        var minimumHeight = Math.Max(button.MinimumSize.Height, preferred.Height);

        if (button.MaximumSize.Width > 0 && button.MaximumSize.Width < minimumWidth)
        {
            button.MaximumSize = new Size(minimumWidth, button.MaximumSize.Height);
        }

        if (button.MaximumSize.Height > 0 && button.MaximumSize.Height < minimumHeight)
        {
            button.MaximumSize = new Size(button.MaximumSize.Width, minimumHeight);
        }

        button.MinimumSize = new Size(minimumWidth, minimumHeight);
        button.Width = Math.Max(button.Width, minimumWidth);
        button.Height = Math.Max(button.Height, minimumHeight);
    }

    private bool IsListWindowControl(Control control) =>
        ReferenceEquals(control, _channelsList)
        || ReferenceEquals(control, _moviesList)
        || ReferenceEquals(control, _seriesList)
        || ReferenceEquals(control, _localVideosList)
        || ReferenceEquals(control, _localPicturesList)
        || ReferenceEquals(control, _favoritesSimpleList);

    private void ApplyThemeRecursive(Control parent, Color back, Color fore, bool forceDark = false)
    {
        var useDark = forceDark || _darkMode;

        foreach (Control c in parent.Controls)
        {
            if (c is Label label)
            {
                label.Text = RemoveTrailingHeadingColon(label.Text);
            }

            ApplyNativeScrollBarTheme(c, darkMode: true);

            if (c is VideoView)
            {
                continue;
            }

            if (ReferenceEquals(c, _volumePercentLabel))
            {
                c.BackColor = Color.Transparent;
                c.ForeColor = _darkMode ? Color.White : SystemColors.ControlText;
            }
            else if (ReferenceEquals(c, _searchLabel))
            {
                c.BackColor = back;
                c.ForeColor = Color.White;
            }
            else if (ReferenceEquals(c, _videoHost))
            {
                c.BackColor = GetPlayerBackdropColor();
                c.ForeColor = fore;
            }
            else if (ReferenceEquals(c, _videoSurfacePanel)
                || ReferenceEquals(c, _screenImageBox)
                || ReferenceEquals(c, _castImageBox)
                || ReferenceEquals(c, _sportsBrowserPanel)
                || ReferenceEquals(c, _localPictureViewer))
            {
                c.BackColor = Color.Black;
                c.ForeColor = Color.White;
            }
            else if (ReferenceEquals(c, _statusLabel))
            {
                c.BackColor = GetPlayerBackdropColor();
                c.ForeColor = _darkMode ? Color.White : SystemColors.ControlText;
                _statusLabel.BorderStyle = BorderStyle.None;
            }
            else if (ReferenceEquals(c, _activeRecordingsStatusPanel))
            {
                c.BackColor = Color.Transparent;
            }
            else if (ReferenceEquals(c, _activeRecordingsStatusDot))
            {
                c.BackColor = Color.Transparent;
                c.ForeColor = Color.Red;
            }
            else if (ReferenceEquals(c, _activeRecordingsStatusLink))
            {
                c.BackColor = Color.Transparent;
                c.ForeColor = Color.White;
                _activeRecordingsStatusLink.LinkColor = Color.White;
                _activeRecordingsStatusLink.ActiveLinkColor = Color.White;
                _activeRecordingsStatusLink.VisitedLinkColor = Color.White;
                _activeRecordingsStatusLink.DisabledLinkColor = Color.White;
                _activeRecordingsStatusLink.LinkBehavior = LinkBehavior.NeverUnderline;
            }
            else if (ReferenceEquals(c, _frontSearchBoxHost))
            {
                c.BackColor = useDark ? DarkInput : SystemColors.Window;
                _frontSearchBox.BackColor = c.BackColor;
                _frontSearchBox.ForeColor = useDark ? DarkText : SystemColors.ControlText;
                _frontSearchPlaceholderLabel.BackColor = _frontSearchBoxHost.BackColor;
                _frontSearchPlaceholderLabel.ForeColor = _placeholderAndCreditText;
                _clearSearchIcon.BackColor = c.BackColor;
                _clearSearchIcon.ForeColor = useDark ? DarkText : SystemColors.ControlText;
                _frontSearchBoxHost.Invalidate();
                UpdateClearSearchIconVisibility();
            }
            else if (ReferenceEquals(c, _clearSearchIcon))
            {
                c.BackColor = _frontSearchBoxHost.BackColor;
                c.ForeColor = _darkMode ? DarkText : SystemColors.ControlText;
                UpdateClearSearchIconVisibility();
            }
            else if (ReferenceEquals(c, _expiryPopupPanel))
            {
                c.BackColor = Color.FromArgb(180, 0, 0);
                c.ForeColor = Color.White;
            }
            else if (ReferenceEquals(c, _expiryPopupLabel))
            {
                c.BackColor = Color.Transparent;
                c.ForeColor = Color.White;
            }
            else if (ReferenceEquals(c, _expiryPopupCloseButton))
            {
                var b = (Button)c;
                b.UseVisualStyleBackColor = false;
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.BorderColor = Color.White;
                b.FlatAppearance.MouseOverBackColor = Color.FromArgb(210, 0, 0);
                b.FlatAppearance.MouseDownBackColor = Color.DarkRed;
                b.BackColor = Color.DarkRed;
                b.ForeColor = Color.White;
                b.Text = "OK";
                CenterButtonText(b);
            }
            else if (c is Button sidebarButton && ReferenceEquals(sidebarButton.Parent, _sidebarNav))
            {
                sidebarButton.UseVisualStyleBackColor = false;
                sidebarButton.FlatStyle = FlatStyle.Flat;
                sidebarButton.FlatAppearance.BorderSize = 0;
                sidebarButton.BackColor = useDark ? DarkSurface : SystemColors.Control;
                sidebarButton.ForeColor = _simpleMode ? Color.White : fore;
                sidebarButton.Padding = Padding.Empty;
                sidebarButton.MinimumSize = Size.Empty;
                sidebarButton.Cursor = Cursors.Hand;
                sidebarButton.FlatAppearance.MouseOverBackColor = sidebarButton.BackColor;
                sidebarButton.FlatAppearance.MouseDownBackColor = ReferenceEquals(sidebarButton, _sidebarTvGuideButton) || ReferenceEquals(sidebarButton, _sidebarTvGuideSearchButton) || ReferenceEquals(sidebarButton, _sidebarSportStreamButton)
                    ? sidebarButton.BackColor
                    : Color.FromArgb(64, 64, 64);
            }
            else if (_simpleMode && c is Button pageButton && IsPageNavigationButton(pageButton))
            {
                pageButton.Visible = false;
            }
            else if (c is Button headerIconButton && IsPagedHeaderButton(headerIconButton))
            {
                ConfigureHeaderNavigationButton(headerIconButton);
            }
            else if (c is Button b)
            {
                b.UseVisualStyleBackColor = false;
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.BorderColor = useDark ? DarkBorder : Color.Silver;
                b.FlatAppearance.MouseOverBackColor = useDark ? DarkAccentHover : SystemColors.ControlLight;
                b.FlatAppearance.MouseDownBackColor = useDark ? DarkAccent : SystemColors.ControlDark;
                b.BackColor = useDark ? DarkInput : SystemColors.ControlLight;
                b.ForeColor = _simpleMode ? Color.White : fore;
                b.Padding = new Padding(8, 4, 8, 4);
                b.MinimumSize = new Size(72, 32);
                b.AutoEllipsis = false;
                if (ReferenceEquals(b, _seeLiveButton))
                {
                    ConfigureSeeLiveButton();
                }
                else if (ReferenceEquals(b, _tvGuideButton))
                {
                    ConfigureTvGuideButton();
                }
                else if (ReferenceEquals(b, _playPauseButton))
                {
                    ConfigurePlaybackIconButton();
                }
                else if (ReferenceEquals(b, _muteButton))
                {
                    ConfigureMuteButton();
                }
                else if (ReferenceEquals(b, _vlcButton))
                {
                    ConfigureVlcButton();
                    UpdateVlcButtonState();
                }
                else if (ReferenceEquals(b, _recordButton))
                {
                    ConfigureRecordButton();
                }
                else if (ReferenceEquals(b, _fullscreenButton))
                {
                    ConfigureFullscreenButton();
                }
                else if (ReferenceEquals(b, _castButton))
                {
                    ConfigurePlaybackControlButton(b);
                    ApplyCastButtonVisualState();
                }
                else if (ReferenceEquals(b, _subtitleButton) || ReferenceEquals(b, _audioButton))
                {
                    ConfigurePlaybackControlButton(b);
                }
                else if (ReferenceEquals(b, _downloadMinimizedButton))
                {
                    var downloadButtonSize = new Size(42, 42);
                    b.MinimumSize = downloadButtonSize;
                    b.MaximumSize = downloadButtonSize;
                    b.Size = downloadButtonSize;
                    b.Padding = Padding.Empty;
                    b.Text = string.Empty;
                    b.Image = GetButtonImage(DownloadButtonImageFileName, 1.5f);
                    b.FlatAppearance.BorderSize = 0;
                    b.FlatAppearance.MouseDownBackColor = Color.Transparent;
                    b.FlatAppearance.MouseOverBackColor = Color.Transparent;
                    b.UseVisualStyleBackColor = false;
                    b.BackColor = Color.Transparent;
                    b.ForeColor = Color.Transparent;
                    b.TabStop = false;
                    b.NotifyDefault(false);
                    PositionDownloadMinimizedButton();
                }
                else if (ReferenceEquals(b, _clearSearchButton))
                {
                    b.Height = _frontSearchBox.Height;
                    b.MinimumSize = new Size(0, _frontSearchBox.Height);
                    b.MaximumSize = new Size(0, _frontSearchBox.Height);
                    b.Padding = Padding.Empty;
                    ApplySearchButtonImage(_clearSearchButton, ClearSearchButtonImageFileName, L("Ryd", "Clear"));
                }
                else if (ReferenceEquals(b, _headerMenuButton))
                {
                    if (_simpleMode)
                    {
                        ApplyHeaderMenuButtonImage();
                        b.FlatStyle = FlatStyle.Flat;
                        b.FlatAppearance.BorderSize = 0;
                        b.Padding = Padding.Empty;
                        b.Width = HeaderMenuIconButtonSize;
                        b.Height = HeaderMenuIconButtonSize;
                        b.ForeColor = Color.White;
                        b.BackColor = _darkMode ? DarkSurface : Color.Black;
                        b.FlatAppearance.MouseOverBackColor = b.BackColor;
                        b.FlatAppearance.MouseDownBackColor = b.BackColor;
                        CenterButtonText(b);
                        continue;
                    }

                    b.FlatStyle = FlatStyle.Flat;
                    b.FlatAppearance.BorderSize = 0;
                    b.FlatAppearance.BorderColor = _darkMode ? DarkSurface : Color.Black;
                    b.FlatAppearance.MouseOverBackColor = b.BackColor;
                    b.FlatAppearance.MouseDownBackColor = b.BackColor;
                    b.Padding = Padding.Empty;
                    b.BackColor = _darkMode ? DarkSurface : Color.Black;
                    b.FlatAppearance.MouseOverBackColor = b.BackColor;
                    b.FlatAppearance.MouseDownBackColor = b.BackColor;
                    b.ForeColor = Color.White;
                    ApplyHeaderMenuButtonImage();
                }
                else if (ReferenceEquals(b, _epgBackButton) || ReferenceEquals(b, _epgForwardButton))
                {
                    b.MinimumSize = new Size(32, 24);
                    b.Padding = new Padding(0);
                    b.AutoEllipsis = false;
                    b.FlatAppearance.BorderSize = 0;
                    b.BackColor = b.Parent?.BackColor ?? (useDark ? DarkSurface : SystemColors.Control);
                    b.FlatAppearance.BorderColor = b.BackColor;
                    b.FlatAppearance.MouseOverBackColor = b.BackColor;
                    b.FlatAppearance.MouseDownBackColor = b.BackColor;
                }
                else if (ReferenceEquals(b, _channelsBackButton)
                    || ReferenceEquals(b, _seriesBackButton)
                    || ReferenceEquals(b, _localVideosBackButton)
                    || ReferenceEquals(b, _localPicturesBackButton)
                    || ReferenceEquals(b, _favoritesSeriesBackButton))
                {
                    b.MinimumSize = Size.Empty;
                    b.MaximumSize = Size.Empty;
                    b.Padding = Padding.Empty;
                    b.AutoEllipsis = false;
                    b.FlatStyle = FlatStyle.Flat;
                    b.FlatAppearance.BorderSize = 0;
                    b.BackColor = b.Parent?.BackColor ?? (_darkMode ? DarkInput : SystemColors.Window);
                    b.FlatAppearance.BorderColor = b.BackColor;
                    b.FlatAppearance.MouseOverBackColor = b.BackColor;
                    b.FlatAppearance.MouseDownBackColor = b.BackColor;
                    ApplyPlaybackButtonImage(b, BackButtonImageFileName, L("Tilbage", "Back"));
                    b.MinimumSize = Size.Empty;
                    b.MaximumSize = Size.Empty;
                    b.ImageAlign = ContentAlignment.MiddleCenter;
                }

                if (_simpleMode && IsSimpleModePlaybackButton(b))
                {
                    b.FlatStyle = FlatStyle.Flat;
                    b.FlatAppearance.BorderSize = 1;
                    ApplyStandardPlaybackButtonColors(b);
                }

                if (!ReferenceEquals(b, _playPauseButton)
                    && !ReferenceEquals(b, _seeLiveButton)
                    && !ReferenceEquals(b, _channelsBackButton)
                    && !ReferenceEquals(b, _seriesBackButton)
                    && !ReferenceEquals(b, _localVideosBackButton)
                    && !ReferenceEquals(b, _localPicturesBackButton)
                    && !ReferenceEquals(b, _favoritesSeriesBackButton))
                {
                    CenterButtonText(b);
                }
            }
            else if (ReferenceEquals(c, _recordButtonIndicatorLabel))
            {
                ConfigureRecordingIndicator(GetLiveRecordingForCurrentChannel() is not null || TryGetRunningScheduledRecordingForCurrentChannel(out _, out _));
            }
            else if (c is DateTimePicker dateTimePicker)
            {
                ApplyDarkDateTimePickerTheme(dateTimePicker);
            }
            else if (c is ComboBox comboBox)
            {
                ConfigureDarkComboBox(comboBox);
            }
            else if (c is TextBox textBox)
            {
                textBox.BorderStyle = ReferenceEquals(textBox, _frontSearchBox)
                    ? BorderStyle.None
                    : useDark ? BorderStyle.FixedSingle : BorderStyle.Fixed3D;
                textBox.BackColor = useDark ? DarkInput : Color.White;
                textBox.ForeColor = fore;
            }
            else if (IsListWindowControl(c))
            {
                c.BackColor = _simpleMode ? DarkInput : useDark ? DarkSurface : SystemColors.Control;
                c.ForeColor = fore;
            }
            else if (c is ListView listView)
            {
                ConfigureDarkListView(listView);
            }
            else if (c is ListBox or TabPage or DataGridView or TreeView)
            {
                c.BackColor = _simpleMode ? DarkInput : useDark ? DarkInput : Color.White;
                c.ForeColor = fore;
            }
            else if (c is Panel framePanel && Equals(framePanel.Tag, CleanListFrameTag))
            {
                framePanel.BackColor = useDark ? DarkBorder : Color.Silver;
                framePanel.ForeColor = fore;
            }
            else if (_simpleMode && ReferenceEquals(c, _volumePanel))
            {
                c.BackColor = Color.Transparent;
                c.ForeColor = fore;
            }
            else if (c is Panel panel && ReferenceEquals(panel, _playerControls))
            {
                panel.BackColor = Color.Black;
                panel.ForeColor = fore;
            }
            else
            {
                c.BackColor = back;
                c.ForeColor = fore;
            }

            ApplyThemeRecursive(c, back, fore, forceDark);
        }
    }

    private static string RemoveTrailingHeadingColon(string text)
    {
        var trimmed = text.TrimEnd();
        if (!trimmed.EndsWith(":", StringComparison.Ordinal))
        {
            return text;
        }

        return trimmed[..^1] + text[trimmed.Length..];
    }

    private void ToggleLoading(bool loading)
    {
        _credentialsButton.Enabled = !loading;
        _refreshPlaylistMenu.Enabled = !loading;
        _refreshEpgMenu.Enabled = !loading;
        _favoriteButton.Enabled = !loading;
        _downloadButton.Enabled = !loading;
        _castButton.Enabled = !loading;
        Cursor = loading ? Cursors.WaitCursor : Cursors.Default;
    }

    private void SchedulePlaybackControlLayoutRefresh()
    {
        if (_isClosing || IsDisposed)
        {
            return;
        }

        _playbackLayoutRefreshTimer.Stop();
        _playbackLayoutRefreshTimer.Start();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        ApplyMaximizedWorkingArea();
        if (WindowState == FormWindowState.Minimized && (_minimizeCloseToTray || _trayOnly))
        {
            HideToNotificationArea();
        }

        if (_lastWindowState == FormWindowState.Maximized && WindowState == FormWindowState.Normal)
        {
            CenterRestoredWindow();
        }

        _lastWindowState = WindowState;
        if (WindowState != FormWindowState.Maximized && _expiryWarningImageBox.Visible)
        {
            HideExpiryWarningImage();
        }

        ApplySidebarHiddenState();
        ApplySearchBarResponsiveVisibility();
        PositionExpiryPopup();
        PositionInAppDialogHost();
        SchedulePlaybackControlLayoutRefresh();
    }

    private void CenterRestoredWindow()
    {
        if (WindowState != FormWindowState.Normal)
        {
            return;
        }

        var screen = IsHandleCreated ? Screen.FromHandle(Handle) : Screen.PrimaryScreen;
        if (screen is null)
        {
            return;
        }

        var area = screen.WorkingArea;
        var width = Math.Min(Width, area.Width);
        var height = Math.Min(Height, area.Height);
        if (Size != new Size(width, height))
        {
            Size = new Size(width, height);
        }

        Location = new Point(
            area.Left + Math.Max(0, (area.Width - Width) / 2),
            area.Top + Math.Max(0, (area.Height - Height) / 2));
    }

    private bool IsStreamingOrTvGuideLoadInProgress() => _playlistRefreshInProgress || _epgRefreshInProgress;

    private bool ConfirmCloseApplication()
    {
        if (_resettingApp)
        {
            return true;
        }

        var message = IsStreamingOrTvGuideLoadInProgress()
            ? "Der er stadig ved at blive indlæst/opdateret en streamingtjeneste eller TV-Guide. Er du sikker på, at du vil lukke appen?"
            : "Er du sikker på, at du vil lukke appen?";
        var result = ShowConfirmationDialog(message, "Luk app", MessageBoxButtons.YesNo);
        return result == DialogResult.Yes;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!ConfirmCloseApplication())
        {
            e.Cancel = true;
            return;
        }

        if (!_allowExitFromTray && !_resettingApp && (_minimizeCloseToTray || _trayOnly))
        {
            e.Cancel = true;
            HideToNotificationArea();
            SaveState();
            return;
        }

        _isClosing = true;
        StopMediaPlayerForShutdown();
        Hide();
        _stateSaveDebounceTimer.Stop();
        if (!_resettingApp)
        {
            SaveState();
        }

        _appShutdownCancellation.Cancel();
        _downloadCancellationTokenSource?.Cancel();
        foreach (var recording in _scheduledRecordings.Values)
        {
            recording.Cancellation.Cancel();
        }

        foreach (var recording in _activeLiveRecordings)
        {
            recording.Cancellation.Cancel();
        }

        _playbackTimer.Stop();
        _fullscreenControlsHideTimer.Stop();
        _fullscreenPointerPollTimer.Stop();
        _playbackPointerPollTimer.Stop();
        _statusResetTimer.Stop();
        StopVlcPlaybackProcess();
        if (_fullscreenShortcutMessageFilter is not null)
        {
            Application.RemoveMessageFilter(_fullscreenShortcutMessageFilter);
            _fullscreenShortcutMessageFilter = null;
        }

        base.OnFormClosing(e);
    }


    private void StopMediaPlayerForShutdown()
    {
        _stopRequestedByUser = true;
        _playbackTimer.Stop();
        _playbackSingleClickTimer.Stop();
        TryPlaybackRestartOperation(() => _mediaPlayer.SetPause(true));
        TryPlaybackRestartOperation(() => _mediaPlayer.Stop());
        TryPlaybackRestartOperation(() => _mediaPlayer.SetRenderer(null));
        _currentPlayingItem = null;
        _mutedForInstantPause = false;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _isClosing = true;
            StopMediaPlayerForShutdown();
            Application.RemoveMessageFilter(this);
            foreach (var discoverer in _rendererDiscoverers)
            {
                discoverer.Stop();
                discoverer.Dispose();
            }
            _rendererDiscoverers.Clear();
            _downloadCancellationTokenSource?.Cancel();
            _downloadCancellationTokenSource?.Dispose();
            if (_downloadProgressDialog is { IsDisposed: false } downloadDialog)
            {
                _closingDownloadProgressDialog = true;
                try
                {
                    downloadDialog.Close();
                    downloadDialog.Dispose();
                    _downloadProgressDialog = null;
                }
                finally
                {
                    _closingDownloadProgressDialog = false;
                }
            }

            _appShutdownCancellation.Cancel();
            _appShutdownCancellation.Dispose();
            foreach (var recording in _scheduledRecordings.Values)
            {
                recording.Cancellation.Cancel();
                recording.Cancellation.Dispose();
            }
            _scheduledRecordings.Clear();
            foreach (var recording in _activeLiveRecordings)
            {
                recording.Cancellation.Cancel();
                recording.Cancellation.Dispose();
            }

            _activeLiveRecordings.Clear();
            if (_fullscreenForm is not null)
            {
                ExitVideoFullscreen();
            }

            StopVlcPlaybackProcess();

            if (_fullscreenShortcutMessageFilter is not null)
            {
                Application.RemoveMessageFilter(_fullscreenShortcutMessageFilter);
                _fullscreenShortcutMessageFilter = null;
            }

            _playbackTimer.Stop();
            _playbackTimer.Dispose();
            _fullscreenControlsHideTimer.Stop();
            _fullscreenControlsHideTimer.Dispose();
            _fullscreenPointerPollTimer.Stop();
            _fullscreenPointerPollTimer.Dispose();
            _playbackPointerPollTimer.Stop();
            _playbackPointerPollTimer.Dispose();
            _playbackSingleClickTimer.Stop();
            _playbackSingleClickTimer.Dispose();
            _statusResetTimer.Stop();
            _statusResetTimer.Dispose();
            _expiryWarningImageTimer.Stop();
            _expiryWarningImageTimer.Dispose();
            _expiryPopupTimer.Stop();
            _expiryPopupTimer.Dispose();
            _stateSaveDebounceTimer.Stop();
            _stateSaveDebounceTimer.Dispose();
            _startupNetworkRetryTimer.Stop();
            _startupNetworkRetryTimer.Dispose();
            _playbackLayoutRefreshTimer.Stop();
            _playbackLayoutRefreshTimer.Dispose();
            _localPictureFullscreenControlsHideTimer.Dispose();
            _localPictureSlideshowTimer.Dispose();
            _epgProgramToolTip.Dispose();
            _playlistItemToolTip.Dispose();
            _playbackHoverMenu.Dispose();
            HideLocalPictureViewer();
            ClearFavoriteChannelImageCache();
            DisposeAppLogoImage();
            _notifyIcon.Visible = false;
            _notifyIcon.Icon = null;
            _notifyIcon.Dispose();
            _notifyIconMenu.Dispose();
            _sidebarAddMenu.Dispose();
            DisposeAppIcon();
            _sportsBrowser.Dispose();
            _expiryWarningImageBox.Image?.Dispose();
            _expiryWarningImageBox.Image = null;
            _screenImageBox.Image?.Dispose();
            _screenImageBox.Image = null;
            _localPictureCastMedia?.Dispose();
            _localPictureCastMedia = null;
            _localPictureGoogleCastSender?.Dispose();
            _localPictureGoogleCastSender = null;
            StopLocalPictureCastServer();
            DeleteLocalPictureCastVideo();
            _castImageBox.Image?.Dispose();
            _castImageBox.Image = null;
            _playPauseButton.Image = null;
            foreach (var image in _buttonImages.Values)
            {
                image.Dispose();
            }
            _buttonImages.Clear();
            _mediaPlayer.Dispose();
            _libVlc.Dispose();
        }

        base.Dispose(disposing);
    }

    private sealed record GoogleCastDevice(string Name, IPAddress Address, int Port);

    private sealed class GoogleCastPictureSender : IDisposable
    {
        private const string ReceiverNamespace = "urn:x-cast:com.google.cast.receiver";
        private const string ConnectionNamespace = "urn:x-cast:com.google.cast.tp.connection";
        private const string HeartbeatNamespace = "urn:x-cast:com.google.cast.tp.heartbeat";
        private const string MediaNamespace = "urn:x-cast:com.google.cast.media";
        private const string DefaultMediaReceiverAppId = "CC1AD845";
        private readonly GoogleCastDevice _device;
        private TcpClient? _client;
        private SslStream? _stream;
        private string? _transportId;
        private int _requestId;

        public GoogleCastPictureSender(GoogleCastDevice device)
        {
            _device = device;
        }

        public static IReadOnlyList<GoogleCastDevice> DiscoverDevices(TimeSpan timeout)
        {
            var devices = new Dictionary<string, GoogleCastDevice>(StringComparer.OrdinalIgnoreCase);
            using var udp = new UdpClient(AddressFamily.InterNetwork);
            udp.Client.ReceiveTimeout = Math.Max(250, (int)timeout.TotalMilliseconds);
            udp.MulticastLoopback = false;
            var query = BuildMdnsQuery("_googlecast._tcp.local");
            udp.Send(query, query.Length, new IPEndPoint(IPAddress.Parse("224.0.0.251"), 5353));

            var deadline = DateTime.UtcNow + timeout;
            var services = new Dictionary<string, (string Host, int Port, string Name)>(StringComparer.OrdinalIgnoreCase);
            var addresses = new Dictionary<string, IPAddress>(StringComparer.OrdinalIgnoreCase);
            while (DateTime.UtcNow < deadline)
            {
                try
                {
                    var remote = new IPEndPoint(IPAddress.Any, 0);
                    var response = udp.Receive(ref remote);
                    ParseMdnsResponse(response, services, addresses);
                    foreach (var service in services.Values)
                    {
                        if (addresses.TryGetValue(service.Host, out var address))
                        {
                            devices[service.Name] = new GoogleCastDevice(service.Name, address, service.Port);
                        }
                    }
                }
                catch (SocketException)
                {
                    break;
                }
            }

            return devices.Values.ToList();
        }

        public async Task CastImageAsync(string imageUrl, string title, string contentType)
        {
            await EnsureConnectedAsync();
            if (string.IsNullOrWhiteSpace(_transportId))
            {
                throw new InvalidOperationException("Chromecast receiver kunne ikke startes.");
            }

            await SendJsonAsync(MediaNamespace, _transportId, new
            {
                type = "LOAD",
                requestId = NextRequestId(),
                autoplay = true,
                currentTime = 0,
                media = new
                {
                    contentId = imageUrl,
                    streamType = "BUFFERED",
                    contentType,
                    metadata = new
                    {
                        metadataType = 4,
                        title,
                        images = new[] { new { url = imageUrl } }
                    }
                }
            });
        }

        public async Task StopAsync()
        {
            if (_stream is null || string.IsNullOrWhiteSpace(_transportId))
            {
                return;
            }

            try
            {
                await SendJsonAsync(MediaNamespace, _transportId, new
                {
                    type = "STOP",
                    requestId = NextRequestId()
                });
            }
            catch
            {
                // The Chromecast may already have closed the media session.
            }
        }

        private async Task EnsureConnectedAsync()
        {
            if (_stream is not null && !string.IsNullOrWhiteSpace(_transportId))
            {
                return;
            }

            _client = new TcpClient();
            await _client.ConnectAsync(_device.Address, _device.Port);
            _stream = new SslStream(_client.GetStream(), leaveInnerStreamOpen: false, (_, _, _, _) => true);
            await _stream.AuthenticateAsClientAsync(_device.Address.ToString());
            await SendJsonAsync(ConnectionNamespace, "receiver-0", new { type = "CONNECT" });
            await SendJsonAsync(HeartbeatNamespace, "receiver-0", new { type = "PING" });
            await SendJsonAsync(ReceiverNamespace, "receiver-0", new
            {
                type = "LAUNCH",
                requestId = NextRequestId(),
                appId = DefaultMediaReceiverAppId
            });

            _transportId = await WaitForTransportIdAsync();
            await SendJsonAsync(ConnectionNamespace, _transportId, new { type = "CONNECT" });
        }

        private async Task<string> WaitForTransportIdAsync()
        {
            var deadline = DateTime.UtcNow.AddSeconds(8);
            while (DateTime.UtcNow < deadline)
            {
                var message = await ReadCastMessageAsync();
                if (!string.Equals(message.Namespace, ReceiverNamespace, StringComparison.Ordinal)
                    || string.IsNullOrWhiteSpace(message.Payload))
                {
                    continue;
                }

                using var json = JsonDocument.Parse(message.Payload);
                if (!json.RootElement.TryGetProperty("status", out var status)
                    || !status.TryGetProperty("applications", out var applications))
                {
                    continue;
                }

                foreach (var application in applications.EnumerateArray())
                {
                    if (application.TryGetProperty("transportId", out var transportIdElement))
                    {
                        var transportId = transportIdElement.GetString();
                        if (!string.IsNullOrWhiteSpace(transportId))
                        {
                            return transportId;
                        }
                    }
                }
            }

            throw new TimeoutException("Chromecast receiver svarede ikke.");
        }

        private int NextRequestId()
        {
            return ++_requestId;
        }

        private Task SendJsonAsync(string @namespace, string destinationId, object payload)
        {
            var json = JsonSerializer.Serialize(payload);
            return SendCastMessageAsync(@namespace, destinationId, json);
        }

        private async Task SendCastMessageAsync(string @namespace, string destinationId, string payload)
        {
            if (_stream is null)
            {
                throw new InvalidOperationException("Chromecast-forbindelsen er ikke åben.");
            }

            var body = EncodeCastMessage("sender-0", destinationId, @namespace, payload);
            var length = BitConverter.GetBytes(IPAddress.HostToNetworkOrder(body.Length));
            await _stream.WriteAsync(length.AsMemory(0, length.Length));
            await _stream.WriteAsync(body.AsMemory(0, body.Length));
            await _stream.FlushAsync();
        }

        private async Task<(string Namespace, string Payload)> ReadCastMessageAsync()
        {
            if (_stream is null)
            {
                throw new InvalidOperationException("Chromecast-forbindelsen er ikke åben.");
            }

            var lengthBuffer = new byte[4];
            await ReadExactlyAsync(_stream, lengthBuffer);
            var length = IPAddress.NetworkToHostOrder(BitConverter.ToInt32(lengthBuffer, 0));
            var body = new byte[length];
            await ReadExactlyAsync(_stream, body);
            return DecodeCastMessage(body);
        }

        private static async Task ReadExactlyAsync(Stream stream, byte[] buffer)
        {
            var offset = 0;
            while (offset < buffer.Length)
            {
                var read = await stream.ReadAsync(buffer.AsMemory(offset, buffer.Length - offset));
                if (read == 0)
                {
                    throw new IOException("Chromecast-forbindelsen blev lukket.");
                }

                offset += read;
            }
        }

        private static byte[] EncodeCastMessage(string sourceId, string destinationId, string @namespace, string payload)
        {
            using var stream = new MemoryStream();
            WriteVarintField(stream, 1, 0);
            WriteStringField(stream, 2, sourceId);
            WriteStringField(stream, 3, destinationId);
            WriteStringField(stream, 4, @namespace);
            WriteVarintField(stream, 5, 0);
            WriteStringField(stream, 6, payload);
            return stream.ToArray();
        }

        private static (string Namespace, string Payload) DecodeCastMessage(byte[] message)
        {
            var index = 0;
            var messageNamespace = string.Empty;
            var payload = string.Empty;
            while (index < message.Length)
            {
                var key = ReadVarint(message, ref index);
                var field = (int)(key >> 3);
                var wireType = (int)(key & 0x7);
                if (wireType == 2)
                {
                    var length = (int)ReadVarint(message, ref index);
                    var value = Encoding.UTF8.GetString(message, index, length);
                    index += length;
                    if (field == 4)
                    {
                        messageNamespace = value;
                    }
                    else if (field == 6)
                    {
                        payload = value;
                    }
                }
                else if (wireType == 0)
                {
                    _ = ReadVarint(message, ref index);
                }
                else
                {
                    break;
                }
            }

            return (messageNamespace, payload);
        }

        private static void WriteStringField(Stream stream, int field, string value)
        {
            var bytes = Encoding.UTF8.GetBytes(value);
            WriteVarint(stream, (ulong)((field << 3) | 2));
            WriteVarint(stream, (ulong)bytes.Length);
            stream.Write(bytes, 0, bytes.Length);
        }

        private static void WriteVarintField(Stream stream, int field, ulong value)
        {
            WriteVarint(stream, (ulong)(field << 3));
            WriteVarint(stream, value);
        }

        private static void WriteVarint(Stream stream, ulong value)
        {
            while (value >= 0x80)
            {
                stream.WriteByte((byte)(value | 0x80));
                value >>= 7;
            }

            stream.WriteByte((byte)value);
        }

        private static ulong ReadVarint(byte[] data, ref int index)
        {
            ulong value = 0;
            var shift = 0;
            while (index < data.Length)
            {
                var b = data[index++];
                value |= (ulong)(b & 0x7F) << shift;
                if ((b & 0x80) == 0)
                {
                    break;
                }

                shift += 7;
            }

            return value;
        }

        private static byte[] BuildMdnsQuery(string serviceName)
        {
            using var stream = new MemoryStream();
            stream.Write(new byte[] { 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0 });
            WriteDnsName(stream, serviceName);
            stream.Write(new byte[] { 0, 12, 0, 1 });
            return stream.ToArray();
        }

        private static void ParseMdnsResponse(byte[] response, Dictionary<string, (string Host, int Port, string Name)> services, Dictionary<string, IPAddress> addresses)
        {
            if (response.Length < 12)
            {
                return;
            }

            var questionCount = ReadUInt16(response, 4);
            var answerCount = ReadUInt16(response, 6) + ReadUInt16(response, 8) + ReadUInt16(response, 10);
            var offset = 12;
            for (var i = 0; i < questionCount; i++)
            {
                _ = ReadDnsName(response, ref offset);
                offset += 4;
            }

            for (var i = 0; i < answerCount && offset < response.Length; i++)
            {
                var name = ReadDnsName(response, ref offset);
                var type = ReadUInt16(response, offset);
                offset += 2;
                offset += 2; // class
                offset += 4; // ttl
                var length = ReadUInt16(response, offset);
                offset += 2;
                var dataOffset = offset;
                if (dataOffset + length > response.Length)
                {
                    return;
                }

                if (type == 1 && length == 4)
                {
                    addresses[name] = new IPAddress(response.AsSpan(dataOffset, 4));
                }
                else if (type == 33)
                {
                    var srvOffset = dataOffset + 6;
                    var port = ReadUInt16(response, dataOffset + 4);
                    var host = ReadDnsName(response, ref srvOffset);
                    services[name] = (host, port, GetCastFriendlyName(name));
                }

                offset = dataOffset + length;
            }
        }

        private static string GetCastFriendlyName(string serviceName)
        {
            const string suffix = "._googlecast._tcp.local";
            return serviceName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)
                ? serviceName[..^suffix.Length].Replace("\\032", " ")
                : serviceName.Replace("\\032", " ");
        }

        private static ushort ReadUInt16(byte[] data, int offset)
        {
            return (ushort)((data[offset] << 8) | data[offset + 1]);
        }

        private static string ReadDnsName(byte[] data, ref int offset)
        {
            var labels = new List<string>();
            var jumped = false;
            var current = offset;
            while (current < data.Length)
            {
                var length = data[current++];
                if (length == 0)
                {
                    break;
                }

                if ((length & 0xC0) == 0xC0)
                {
                    var pointer = ((length & 0x3F) << 8) | data[current++];
                    if (!jumped)
                    {
                        offset = current;
                    }

                    current = pointer;
                    jumped = true;
                    continue;
                }

                labels.Add(Encoding.UTF8.GetString(data, current, length));
                current += length;
            }

            if (!jumped)
            {
                offset = current;
            }

            return string.Join('.', labels);
        }

        private static void WriteDnsName(Stream stream, string name)
        {
            foreach (var label in name.Split('.'))
            {
                var bytes = Encoding.UTF8.GetBytes(label);
                stream.WriteByte((byte)bytes.Length);
                stream.Write(bytes, 0, bytes.Length);
            }

            stream.WriteByte(0);
        }

        public void Dispose()
        {
            _stream?.Dispose();
            _client?.Dispose();
        }
    }

    private sealed class BorderlessButton : Button
    {
        protected override bool ShowFocusCues => false;
    }

    private sealed class ReadableDisabledButton : Button
    {
        protected override bool ShowFocusCues => false;

        public override void NotifyDefault(bool value)
        {
            base.NotifyDefault(false);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            base.OnPaint(pevent);

            if (Enabled || string.IsNullOrEmpty(Text))
            {
                return;
            }

            var textColor = Enabled
                ? ForeColor.IsEmpty ? SystemColors.ControlText : ForeColor
                : Color.FromArgb(96, 96, 96);
            var textBounds = new Rectangle(
                Padding.Left,
                Padding.Top,
                Math.Max(0, ClientSize.Width - Padding.Horizontal),
                Math.Max(0, ClientSize.Height - Padding.Vertical));
            const TextFormatFlags flags = TextFormatFlags.HorizontalCenter
                | TextFormatFlags.VerticalCenter
                | TextFormatFlags.SingleLine
                | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(pevent.Graphics, Text, Font, textBounds, textColor, flags);
        }
    }

    private sealed class FlickerFreeLabel : Label
    {
        public FlickerFreeLabel()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.UserPaint,
                true);
        }
    }

    private sealed class NonSelectableStatusRichTextBox : RichTextBox
    {
        private const int WmSetFocus = 0x0007;
        private const int WmMouseActivate = 0x0021;
        private const int WmLButtonDblClk = 0x0203;
        private static readonly IntPtr MouseActivateNoActivate = new(3);

        public NonSelectableStatusRichTextBox()
        {
            SetStyle(ControlStyles.UserMouse, true);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyVerticalTextRect();
            HideCaret(Handle);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ApplyVerticalTextRect();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            ApplyVerticalTextRect();
        }

        protected override void OnEnter(EventArgs e)
        {
            base.OnEnter(e);
            ClearCaretAndSelection();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            ClearCaretAndSelection();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            ClearCaretAndSelection();
        }

        protected override void OnDoubleClick(EventArgs e)
        {
            ClearCaretAndSelection();
        }

        protected override void OnSelectionChanged(EventArgs e)
        {
            base.OnSelectionChanged(e);
            ClearCaretAndSelection();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmMouseActivate)
            {
                m.Result = MouseActivateNoActivate;
                return;
            }

            if (m.Msg == WmLButtonDblClk)
            {
                ClearCaretAndSelection();
                return;
            }

            base.WndProc(ref m);
            if (m.Msg == WmSetFocus)
            {
                ClearCaretAndSelection();
            }
        }

        private void ClearCaretAndSelection()
        {
            if (!IsHandleCreated)
            {
                return;
            }

            if (SelectionStart != 0 || SelectionLength != 0)
            {
                Select(0, 0);
            }
            HideCaret(Handle);
        }

        private void ApplyVerticalTextRect()
        {
            if (!IsHandleCreated || ClientSize.Height <= 0)
            {
                return;
            }

            var textHeight = Math.Max(1, Font?.Height ?? 1);
            var top = Math.Max(0, (ClientSize.Height - textHeight) / 2);
            var rect = new NativeRect
            {
                Left = 0,
                Top = top,
                Right = Math.Max(1, ClientSize.Width),
                Bottom = Math.Max(top + textHeight, ClientSize.Height)
            };
            SendMessage(Handle, EmSetRect, IntPtr.Zero, ref rect);
        }
    }

    private sealed class FlickerFreePanel : Panel
    {
        public FlickerFreePanel()
        {
            DoubleBuffered = true;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw,
                true);
        }
    }

    private sealed class FlickerFreeFlowLayoutPanel : FlowLayoutPanel
    {
        public FlickerFreeFlowLayoutPanel()
        {
            DoubleBuffered = true;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw,
                true);
        }
    }

    private sealed class FlickerFreeTableLayoutPanel : TableLayoutPanel
    {
        public FlickerFreeTableLayoutPanel()
        {
            DoubleBuffered = true;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw,
                true);
        }
    }

    private sealed class FlickerFreeListBox : ListBox
    {
        public FlickerFreeListBox()
        {
            DoubleBuffered = true;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw,
                true);
        }
    }

    private sealed class DotSlider : Control
    {
        private const int ThumbDiameter = 14;
        private const int TrackHeight = 4;
        private int _minimum;
        private int _maximum = 100;
        private int _value;

        public DotSlider()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.UserPaint,
                true);
            TabStop = false;
            Cursor = Cursors.Hand;
            Height = 24;
            MinimumSize = new Size(24, 18);
        }

        public event EventHandler? ValueChanged;
        public event EventHandler? Scroll;

        public int Minimum
        {
            get => _minimum;
            set
            {
                _minimum = value;
                if (_maximum < _minimum)
                {
                    _maximum = _minimum;
                }

                Value = _value;
                Invalidate();
            }
        }

        public int Maximum
        {
            get => _maximum;
            set
            {
                _maximum = Math.Max(_minimum, value);
                Value = _value;
                Invalidate();
            }
        }

        public int Value
        {
            get => _value;
            set
            {
                var clamped = Math.Max(_minimum, Math.Min(_maximum, value));
                if (_value == clamped)
                {
                    return;
                }

                _value = clamped;
                Invalidate();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public TickStyle TickStyle { get; set; } = TickStyle.None;
        public bool ShowFilledTrack { get; set; }
        public Color FilledTrackColor { get; set; } = Color.DodgerBlue;

        public void SetValueFromX(int x)
        {
            var track = GetTrackBounds();
            var clampedX = Math.Max(track.Left, Math.Min(track.Right, x));
            var ratio = track.Width <= 0 ? 0d : (clampedX - track.Left) / (double)track.Width;
            Value = _minimum + (int)Math.Round((_maximum - _minimum) * ratio);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Capture = true;
                SetValueFromX(e.X);
                Scroll?.Invoke(this, EventArgs.Empty);
            }

            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (Capture && (e.Button & MouseButtons.Left) == MouseButtons.Left)
            {
                SetValueFromX(e.X);
                Scroll?.Invoke(this, EventArgs.Empty);
            }

            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                SetValueFromX(e.X);
                Capture = false;
                Scroll?.Invoke(this, EventArgs.Empty);
            }

            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            var track = GetTrackBounds();
            var thumbCenterX = GetThumbCenterX(track);
            var centerY = track.Top + track.Height / 2;
            using var trackPen = new Pen(Enabled ? Color.FromArgb(120, 160, 160, 160) : Color.FromArgb(80, 160, 160, 160), TrackHeight)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            e.Graphics.DrawLine(trackPen, track.Left, centerY, track.Right, centerY);

            if (ShowFilledTrack && thumbCenterX > track.Left)
            {
                using var filledPen = new Pen(Enabled ? FilledTrackColor : Color.Gray, TrackHeight)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
                e.Graphics.DrawLine(filledPen, track.Left, centerY, thumbCenterX, centerY);
            }

            var thumbBounds = new Rectangle(
                thumbCenterX - ThumbDiameter / 2,
                centerY - ThumbDiameter / 2,
                ThumbDiameter,
                ThumbDiameter);
            using var thumbBrush = new SolidBrush(Enabled ? FilledTrackColor : Color.Gray);
            using var thumbBorder = new Pen(Color.White, 2f);
            e.Graphics.FillEllipse(thumbBrush, thumbBounds);
            e.Graphics.DrawEllipse(thumbBorder, thumbBounds);
        }

        private Rectangle GetTrackBounds()
        {
            var horizontalPadding = ThumbDiameter / 2 + 2;
            var width = Math.Max(1, ClientSize.Width - horizontalPadding * 2);
            var centerY = ClientSize.Height / 2;
            return new Rectangle(horizontalPadding, centerY - TrackHeight / 2, width, TrackHeight);
        }

        private int GetThumbCenterX(Rectangle track)
        {
            if (_maximum <= _minimum)
            {
                return track.Left;
            }

            var ratio = (_value - _minimum) / (double)(_maximum - _minimum);
            return track.Left + (int)Math.Round(track.Width * ratio);
        }
    }


    private sealed class HiddenTabControl : TabControl
    {
        private const int TcmAdjustRect = 0x1328;

        public bool ShowTabs { get; set; }

        public override Rectangle DisplayRectangle => ShowTabs
            ? base.DisplayRectangle
            : new Rectangle(0, 0, Width, Height);

        protected override void WndProc(ref Message m)
        {
            if (!ShowTabs && m.Msg == TcmAdjustRect && !DesignMode)
            {
                m.Result = IntPtr.Zero;
                return;
            }

            base.WndProc(ref m);
        }
    }

    private sealed class FullscreenShortcutMessageFilter : IMessageFilter
    {
        private const int WmKeyDown = 0x0100;
        private const int WmSysKeyDown = 0x0104;
        private const int WmMouseMove = 0x0200;
        private const int WmLButtonDown = 0x0201;
        private const int WmLButtonUp = 0x0202;
        private const int WmLButtonDblClk = 0x0203;
        private const int WmRButtonDown = 0x0204;
        private const int WmMouseWheel = 0x020A;
        private readonly Func<Keys, bool> _handleShortcut;
        private readonly Action _handlePointerActivity;
        private readonly Func<bool> _handleDoubleClick;
        private readonly Func<bool> _isDoubleClickTarget;
        private DateTime _lastLeftClickUtc = DateTime.MinValue;
        private Point _lastLeftClickPoint = Point.Empty;

        public FullscreenShortcutMessageFilter(
            Func<Keys, bool> handleShortcut,
            Action handlePointerActivity,
            Func<bool> handleDoubleClick,
            Func<bool> isDoubleClickTarget)
        {
            _handleShortcut = handleShortcut;
            _handlePointerActivity = handlePointerActivity;
            _handleDoubleClick = handleDoubleClick;
            _isDoubleClickTarget = isDoubleClickTarget;
        }


        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg is WmKeyDown or WmSysKeyDown)
            {
                var keyCode = (Keys)((int)m.WParam & (int)Keys.KeyCode);
                return _handleShortcut(keyCode);
            }

            if (m.Msg is WmMouseMove or WmLButtonDown or WmRButtonDown or WmMouseWheel)
            {
                _handlePointerActivity();
                return false;
            }

            if (m.Msg == WmLButtonUp)
            {
                _handlePointerActivity();
                if (!_isDoubleClickTarget())
                {
                    _lastLeftClickUtc = DateTime.MinValue;
                    return false;
                }

                return HandleLeftButtonUp();
            }

            if (m.Msg == WmLButtonDblClk)
            {
                _handlePointerActivity();
                _lastLeftClickUtc = DateTime.MinValue;
                return _isDoubleClickTarget() && _handleDoubleClick();
            }

            return false;
        }

        private bool HandleLeftButtonUp()
        {
            var now = DateTime.UtcNow;
            var point = Cursor.Position;
            var doubleClickSize = SystemInformation.DoubleClickSize;
            var isDoubleClick = (now - _lastLeftClickUtc).TotalMilliseconds <= SystemInformation.DoubleClickTime
                && Math.Abs(point.X - _lastLeftClickPoint.X) <= doubleClickSize.Width
                && Math.Abs(point.Y - _lastLeftClickPoint.Y) <= doubleClickSize.Height;

            _lastLeftClickUtc = now;
            _lastLeftClickPoint = point;
            if (!isDoubleClick)
            {
                return false;
            }

            _lastLeftClickUtc = DateTime.MinValue;
            return _handleDoubleClick();
        }
    }

    private sealed class FullscreenVideoForm : Form
    {
        public Func<Keys, bool>? HandleShortcut { get; set; }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            var keyCode = keyData & Keys.KeyCode;
            if (HandleShortcut?.Invoke(keyCode) == true)
            {
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    private sealed record TvGuideSource(string Name, IReadOnlyList<string> Urls)
    {
        public override string ToString() => Name;
    }

    private sealed class PlaylistProfile(
        string name,
        PlaylistSourceType sourceType,
        string serverUrl,
        string username,
        string password,
        string m3uUrl,
        IReadOnlyList<string> epgUrls,
        bool includeChannels,
        bool includeMovies,
        bool includeSeries)
    {
        public string Name { get; } = name;
        public PlaylistSourceType SourceType { get; } = sourceType;
        public string ServerUrl { get; } = serverUrl;
        public string Username { get; } = username;
        public string Password { get; } = password;
        public string M3uUrl { get; } = m3uUrl;
        public IReadOnlyList<string> EpgUrls { get; } = epgUrls
            .Select(x => x.Trim())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        public bool IncludeChannels { get; } = includeChannels;
        public bool IncludeMovies { get; } = includeMovies;
        public bool IncludeSeries { get; } = includeSeries;
        public string SourceKey { get; } = $"{sourceType}|{serverUrl}|{username}|{m3uUrl}";

        public override string ToString() => Name;
    }



    private sealed record LocalVideoBrowserItem(string Path, string DisplayName, bool IsDirectory, bool IsMessage = false)
    {
        public override string ToString() => IsDirectory ? $"📁 {DisplayName}" : DisplayName;
    }

    private sealed record LocalMediaBrowserItem(string Path, string DisplayName, bool IsDirectory, bool IsMessage = false)
    {
        public override string ToString() => IsDirectory ? $"📁 {DisplayName}" : DisplayName;
    }

    private sealed class FavoriteChannelImage
    {
        public string? ImagePngBase64 { get; set; }
    }

    private sealed class FavoriteEpgAssignment
    {
        public int Index { get; set; }
        public int ItemId { get; set; }
        public string? Name { get; set; }
        public string? Url { get; set; }
        public PlaylistItemType ItemType { get; set; }
        public string? EpgChannelId { get; set; }
    }

    private sealed class FavoritesExport
    {
        public DateTime ExportedAtUtc { get; set; }
        public List<PlaylistItem>? Favorites { get; set; }
        public Dictionary<int, string>? FavoriteEpgOverrides { get; set; }
        public List<FavoriteEpgAssignment>? FavoriteEpgAssignments { get; set; }
        public Dictionary<string, FavoriteChannelImage>? FavoriteChannelImages { get; set; }
    }

    private sealed class StreamingSettingsExport
    {
        public DateTime ExportedAtUtc { get; set; }
        public List<SavedProfile>? Profiles { get; set; }
        public List<SavedTvGuideSource>? TvGuideSources { get; set; }
    }

    private sealed class AppState
    {
        public bool DarkMode { get; set; }
        public string? StartupTab { get; set; }
        public int? EpgTimeOffsetHours { get; set; }
        public bool EpgTimeOffsetIsManual { get; set; }
        public string? AppTimeZoneId { get; set; }
        public string? AppTimeZoneLocation { get; set; }
        public string? StartupFavoritesSubTab { get; set; }
        public string? FavoritesSubTab { get; set; }
        public int ActiveChannelFavoriteList { get; set; } = 1;
        public bool EpgEnabled { get; set; } = true;
        public bool? ShowCurrentProgramInFavorites { get; set; }
        public bool CompactFavoritesView { get; set; }
        public bool? AutoPlayNextEpisode { get; set; }
        public string? DefaultChannelSubtitle { get; set; }
        public string? DefaultMovieSubtitle { get; set; }
        public string? DefaultSeriesSubtitle { get; set; }
        public string? DefaultMovieAudio { get; set; }
        public string? DefaultSeriesAudio { get; set; }
        public string? Language { get; set; }
        public List<SavedTvGuideSource>? TvGuideSources { get; set; }
        public bool ShowChannelsTab { get; set; } = true;
        public bool ShowMoviesTab { get; set; } = true;
        public bool ShowSeriesTab { get; set; } = true;
        public bool HideTabsShowFavoritesOnly { get; set; }
        public bool SimpleTabs { get; set; }
        public bool LocalVideosEnabled { get; set; }
        public string? LocalVideosFolderPath { get; set; }
        public bool LocalPicturesEnabled { get; set; }
        public string? LocalPicturesFolderPath { get; set; }
        public bool HideChannelLogos { get; set; }
        public bool SidebarHidden { get; set; }
        public List<string>? SidebarUtilityButtonOrder { get; set; }
        public List<string>? HiddenSidebarUtilityButtons { get; set; }
        public BufferSizePreset BufferSizePreset { get; set; } = BufferSizePreset.Medium;
        public bool? RefreshPlaylistOnStartup { get; set; }
        public bool RefreshPlaylistEvery24Hours { get; set; }
        public bool? RefreshAllPlaylistsOnStartup { get; set; }
        public List<string>? RefreshPlaylistOnStartupSourceKeys { get; set; }
        public bool RefreshEpgOnStartup { get; set; } = true;
        public bool? RefreshAllEpgOnStartup { get; set; }
        public List<string>? RefreshEpgOnStartupKeys { get; set; }
        public bool ShowExpiryNotifications { get; set; } = true;
        public string? RecordingsFolderPath { get; set; }
        public bool ShowStartupSplash { get; set; } = true;
        public bool? ShowAppBanner { get; set; }
        public bool? ShowLogoScreen { get; set; }
        public int? PlaceholderAndCreditColorArgb { get; set; }
        public bool? PlayOnStartup { get; set; } = true;
        public bool OpenWithWindows { get; set; }
        public bool MinimizeCloseToTray { get; set; }
        public bool OpenMinimized { get; set; }
        public bool TrayOnly { get; set; }
        public string? StartupSplashImagePath { get; set; }
        public string? AppIconIcoBase64 { get; set; }
        public string? AppLogoPngBase64 { get; set; }
        public List<string>? HiddenCategoryIds { get; set; }
        public List<string>? HiddenMovieCategories { get; set; }
        public List<string>? HiddenSeriesCategories { get; set; }
        public SavedProfile? ActiveProfile { get; set; }
        public List<SavedProfile>? Profiles { get; set; }
        public List<PlaylistItem>? Favorites { get; set; }
        public List<PlaylistItem>? CachedChannels { get; set; }
        public List<PlaylistItem>? CachedMovies { get; set; }
        public List<PlaylistItem>? CachedSeries { get; set; }
        public PlaylistItem? LastPlayedItem { get; set; }
        public List<string>? WatchedEpisodeKeys { get; set; }
        public Dictionary<string, long>? EpisodePlaybackPositions { get; set; }
        public Dictionary<string, List<SavedEpgEntry>>? CachedEpgEntriesByChannel { get; set; }
        public Dictionary<string, string>? CachedEpgChannelAliases { get; set; }
        public bool CachedEpgLoadedFromUrl { get; set; }
        public Dictionary<int, string>? FavoriteEpgOverrides { get; set; }
        public Dictionary<string, FavoriteChannelImage>? FavoriteChannelImages { get; set; }
    }

    private sealed class SavedTvGuideSource
    {
        public string? Name { get; set; }
        public string? Url { get; set; }
        public List<string>? Urls { get; set; }
    }

    private sealed class SavedProfile
    {
        public string? Name { get; set; }
        public PlaylistSourceType? SourceType { get; set; }
        public string? ServerUrl { get; set; }
        public string? Username { get; set; }
        public string? Password { get; set; }
        public string? M3uUrl { get; set; }
        public string? EpgUrl { get; set; }
        public List<string>? EpgUrls { get; set; }
        public bool? IncludeChannels { get; set; }
        public bool? IncludeMovies { get; set; }
        public bool? IncludeSeries { get; set; }
    }

    private sealed record FavoriteProgramInfo(string CurrentTitle, string NextTitle)
    {
        public static FavoriteProgramInfo Empty { get; } = new(string.Empty, string.Empty);
        public bool IsEmpty => string.IsNullOrWhiteSpace(CurrentTitle) && string.IsNullOrWhiteSpace(NextTitle);
    }

    private sealed record EpgLoadProfile(string SourceKey, IReadOnlyList<string> EpgUrls, IReadOnlySet<string> VisibleChannelLookupKeys, bool FilterToVisibleChannels);

    private sealed record EpgRefreshMenuItem(string Key, string Label, PlaylistProfile Profile, string Url);

    private sealed record EpgLoadResult(
        Dictionary<string, List<EpgEntry>> EntriesByChannel,
        Dictionary<string, string> ChannelAliases,
        bool LoadedFromUrl);

    private sealed record EpgProfileLoadResult(
        Dictionary<string, List<EpgEntry>> EntriesByChannel,
        Dictionary<string, string> ChannelAliases,
        bool LoadedProfileFeed);

    private sealed class EpgEntry(DateTime startUtc, DateTime endUtc, string title)
    {
        public DateTime StartUtc { get; } = startUtc;
        public DateTime EndUtc { get; } = endUtc;
        public string Title { get; } = title;
    }

    private sealed class SavedEpgEntry
    {
        public DateTime StartUtc { get; set; }
        public DateTime EndUtc { get; set; }
        public string? Title { get; set; }
    }

    private sealed class TvGuideSelectorItem(PlaylistItem? channel, string text, bool showAllChannels)
    {
        public static TvGuideSelectorItem AllChannels { get; } = new(null, "Alle favoritkanaler", true);
        public PlaylistItem? Channel { get; } = channel;
        public bool ShowAllChannels { get; } = showAllChannels;
        public override string ToString() => text;

        public TvGuideSelectorItem(PlaylistItem channel)
            : this(channel, channel.Name, false)
        {
        }
    }

    private sealed class TvGuideEpgListItem(PlaylistItem channel, EpgEntry entry, DateTime adjustedStartUtc, DateTime adjustedEndUtc, DateTime startUtc, DateTime endUtc, bool showChannelName)
    {
        public PlaylistItem Channel { get; } = channel;
        public EpgEntry Entry { get; } = entry;
        public DateTime StartUtc { get; } = startUtc;
        public DateTime EndUtc { get; } = endUtc;

        public override string ToString()
        {
            var prefix = showChannelName ? $"{Channel.Name}  |  " : string.Empty;
            return $"{prefix}{FormatEpgDate(adjustedStartUtc)} {adjustedStartUtc:HH:mm} - {adjustedEndUtc:HH:mm}  {Entry.Title}";
        }
    }

    private sealed class EpgDialogListItem(EpgEntry entry, DateTime adjustedStartUtc, DateTime adjustedEndUtc, DateTime startUtc, DateTime endUtc)
    {
        public EpgEntry Entry { get; } = entry;
        public DateTime AdjustedStartUtc { get; } = adjustedStartUtc;
        public DateTime AdjustedEndUtc { get; } = adjustedEndUtc;
        public DateTime StartUtc { get; } = startUtc;
        public DateTime EndUtc { get; } = endUtc;
        public override string ToString() => $"{FormatEpgDate(AdjustedStartUtc)} {AdjustedStartUtc:HH:mm} - {AdjustedEndUtc:HH:mm}  {Entry.Title}";
    }

    private sealed class ActiveRecordingListItem(string text, PlaylistItem channel, Action stop)
    {
        public PlaylistItem Channel { get; } = channel;
        public Action Stop { get; } = stop;
        public override string ToString() => text;
    }

    private sealed class RoundRecordingDot : Panel
    {
        public RoundRecordingDot()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var diameter = Math.Max(1, Math.Min(ClientSize.Width, ClientSize.Height) - 1);
            var bounds = new Rectangle(
                Math.Max(0, (ClientSize.Width - diameter) / 2),
                Math.Max(0, (ClientSize.Height - diameter) / 2),
                diameter,
                diameter);
            using var brush = new SolidBrush(Color.Red);
            e.Graphics.FillEllipse(brush, bounds);
        }
    }

    private sealed class ScheduledRecordingListItem(string key, ScheduledRecording recording, DateTime displayStart, DateTime displayEnd)
    {
        public string Key { get; } = key;
        public ScheduledRecording Recording { get; } = recording;
        public override string ToString()
        {
            var state = Recording.HasStarted ? "I gang" : "Planlagt";
            return $"{state}: {displayStart:dd-MM-yyyy HH:mm} - {displayEnd:HH:mm}  {Recording.Title} ({Recording.Channel.Name})";
        }
    }


    private static int? GetCategorySourceOrder(IEnumerable<PlaylistItem> items)
    {
        var sourceOrders = items
            .Select(item => item.SourceOrder)
            .Where(order => order.HasValue)
            .Select(order => order!.Value)
            .ToList();

        return sourceOrders.Count == 0 ? null : sourceOrders.Min();
    }

    private static IOrderedEnumerable<PlaylistItem> OrderPlaylistItemsForDisplay(IEnumerable<PlaylistItem> items)
    {
        var materialized = items as IList<PlaylistItem> ?? items.ToList();
        var hasSourceOrder = materialized.Any(item => item.SourceOrder.HasValue);
        return hasSourceOrder
            ? materialized
                .OrderBy(item => item.SourceOrder ?? int.MaxValue)
                .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            : materialized.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase);
    }

    private static IOrderedEnumerable<CategoryListItem> OrderCategoriesForDisplay(IEnumerable<CategoryListItem> categories)
    {
        var materialized = categories as IList<CategoryListItem> ?? categories.ToList();
        var hasSourceOrder = materialized.Any(category => category.SourceOrder.HasValue);
        return hasSourceOrder
            ? materialized
                .OrderBy(category => category.SourceOrder ?? int.MaxValue)
                .ThenBy(category => category.Name, StringComparer.OrdinalIgnoreCase)
            : materialized.OrderBy(category => category.Name, StringComparer.OrdinalIgnoreCase);
    }


    private sealed record FavoriteSeasonListItem(string Key, string DisplayName)
    {
        public override string ToString() => DisplayName;
    }


    private sealed class DownloadProgressBarControl : Control
    {
        public int ProgressValue { get; set; }
        public string ProgressText { get; set; } = string.Empty;
        public Color TrackColor { get; set; } = Color.FromArgb(235, 240, 248);
        public Color FillColor { get; set; } = Color.FromArgb(80, 130, 190);
        public Color TextColor { get; set; } = Color.Black;

        public DownloadProgressBarControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var bounds = ClientRectangle;
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return;
            }

            using (var trackBrush = new SolidBrush(TrackColor))
            {
                e.Graphics.FillRectangle(trackBrush, bounds);
            }

            var safePercent = Math.Max(0, Math.Min(100, ProgressValue));
            var fillWidth = (int)Math.Round(bounds.Width * (safePercent / 100d));
            if (fillWidth > 0)
            {
                using var fillBrush = new SolidBrush(FillColor);
                e.Graphics.FillRectangle(fillBrush, new Rectangle(0, 0, fillWidth, bounds.Height));
            }

            TextRenderer.DrawText(
                e.Graphics,
                ProgressText,
                Font,
                bounds,
                TextColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        }
    }

    private sealed class DownloadListEntry(Control row, Label titleLabel, DownloadProgressBarControl progressHost, Control separator)
    {
        public Control Row { get; } = row;
        public Label TitleLabel { get; } = titleLabel;
        public DownloadProgressBarControl ProgressHost { get; } = progressHost;
        public Control Separator { get; } = separator;
        public int ProgressValue { get; set; }
        public string PercentText { get; set; } = "0%";
        public bool CancelRequested { get; set; }
    }

    private sealed record DownloadQueueItem(PlaylistItem Target, DownloadListEntry Entry);


    private sealed class BorderlessIconButton : Button
    {
        protected override bool ShowFocusCues => false;

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Parent?.Focus();
        }
    }

    private sealed class NonMovableDownloadProgressForm : Form
    {
        private const int WmNcLButtonDown = 0x00A1;
        private const int WmSysCommand = 0x0112;
        private const int HtCaption = 0x0002;
        private const int ScMove = 0xF010;

        protected override void WndProc(ref Message m)
        {
            if ((m.Msg == WmNcLButtonDown && m.WParam.ToInt64() == HtCaption)
                || (m.Msg == WmSysCommand && (m.WParam.ToInt64() & 0xFFF0) == ScMove))
            {
                return;
            }

            base.WndProc(ref m);
        }
    }

    private sealed class ScheduledRecording(CancellationTokenSource cancellation, string outputPath, string title, PlaylistItem channel, DateTime startUtc, DateTime endUtc)
    {
        public CancellationTokenSource Cancellation { get; } = cancellation;
        public string OutputPath { get; } = outputPath;
        public string Title { get; } = title;
        public PlaylistItem Channel { get; } = channel;
        public DateTime StartUtc { get; } = startUtc;
        public DateTime EndUtc { get; } = endUtc;
        public bool HasStarted { get; set; }
        public bool StopRequested { get; set; }
    }

    private sealed class LiveRecordingSession(CancellationTokenSource cancellation, Task recordingTask, string outputPath, string sourceUrl, string title, DateTime? endUtc, PlaylistItem channel)
    {
        public CancellationTokenSource Cancellation { get; } = cancellation;
        public Task RecordingTask { get; } = recordingTask;
        public string OutputPath { get; } = outputPath;
        public string SourceUrl { get; } = sourceUrl;
        public string Title { get; } = title;
        public DateTime? EndUtc { get; } = endUtc;
        public PlaylistItem Channel { get; } = channel;
    }

    private sealed class CategoryListItem(string id, string name, int count, int? sourceOrder = null, string? sourceName = null, string? sourceKey = null)
    {
        public string Id { get; } = id;
        public string Name { get; } = name;
        public int Count { get; } = count;
        public int? SourceOrder { get; } = sourceOrder;
        public string? SourceName { get; } = sourceName;
        public string? SourceKey { get; } = sourceKey;

        public override string ToString()
        {
            var name = string.IsNullOrWhiteSpace(SourceName) ? Name : $"{Name} [{SourceName}]";
            return Count > 0 ? $"{name} ({Count})" : name;
        }
    }

    private sealed class TrackOption(int id, string? name)
    {
        public int Id { get; } = id;
        public string Name { get; } = string.IsNullOrWhiteSpace(name) ? $"Spor {id}" : name;
        public override string ToString() => Name;
    }

    private sealed class HorizontalTouchScrollPanel : Panel
    {
        private const int WmMouseHWheel = 0x020E;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmMouseHWheel && HorizontalScroll.Visible)
            {
                var delta = (short)((m.WParam.ToInt64() >> 16) & 0xffff);
                var target = HorizontalScroll.Value + delta;
                target = Math.Max(HorizontalScroll.Minimum, Math.Min(HorizontalScroll.Maximum - HorizontalScroll.LargeChange + 1, target));
                HorizontalScroll.Value = target;
                PerformLayout();
                return;
            }

            base.WndProc(ref m);
        }
    }



    private sealed class ListScopeMenuRenderer : ToolStripProfessionalRenderer
    {
        private static readonly Color BorderColor = Color.FromArgb(99, 204, 255);

        public ListScopeMenuRenderer(Color background)
            : base(new ListScopeMenuColorTable(background))
        {
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            var bounds = new Rectangle(1, 1, Math.Max(0, e.ToolStrip.Width - 3), Math.Max(0, e.ToolStrip.Height - 3));
            using var pen = new Pen(BorderColor, 1);
            e.Graphics.DrawRectangle(pen, bounds);
        }
    }

    private sealed class ListScopeMenuColorTable : ProfessionalColorTable
    {
        private readonly Color _background;

        public ListScopeMenuColorTable(Color background)
        {
            _background = background;
        }

        public override Color MenuItemSelected => DarkAccent;
        public override Color MenuItemSelectedGradientBegin => DarkAccent;
        public override Color MenuItemSelectedGradientEnd => DarkAccent;
        public override Color MenuItemPressedGradientBegin => DarkAccent;
        public override Color MenuItemPressedGradientMiddle => DarkAccent;
        public override Color MenuItemPressedGradientEnd => DarkAccent;
        public override Color MenuItemBorder => DarkAccent;
        public override Color MenuBorder => Color.FromArgb(99, 204, 255);
        public override Color ToolStripDropDownBackground => _background;
        public override Color ToolStripGradientBegin => _background;
        public override Color ToolStripGradientMiddle => _background;
        public override Color ToolStripGradientEnd => _background;
        public override Color ImageMarginGradientBegin => _background;
        public override Color ImageMarginGradientMiddle => _background;
        public override Color ImageMarginGradientEnd => _background;
    }

    private sealed class DarkColorTable : ProfessionalColorTable
    {
        public override Color MenuItemSelected => DarkAccent;
        public override Color MenuItemSelectedGradientBegin => DarkAccent;
        public override Color MenuItemSelectedGradientEnd => DarkAccent;
        public override Color MenuItemPressedGradientBegin => DarkAccent;
        public override Color MenuItemPressedGradientMiddle => DarkAccent;
        public override Color MenuItemPressedGradientEnd => DarkAccent;
        public override Color MenuItemBorder => DarkAccent;
        public override Color MenuBorder => DarkBorder;
        public override Color ToolStripDropDownBackground => DarkPanel;
        public override Color ToolStripGradientBegin => DarkPanel;
        public override Color ToolStripGradientMiddle => DarkPanel;
        public override Color ToolStripGradientEnd => DarkPanel;
        public override Color ImageMarginGradientBegin => DarkPanel;
        public override Color ImageMarginGradientMiddle => DarkPanel;
        public override Color ImageMarginGradientEnd => DarkPanel;
    }

    private sealed class DarkContextMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkContextMenuRenderer()
            : base(new DarkColorTable())
        {
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = DarkText;
            base.OnRenderArrow(e);
        }
    }

    private sealed class AppMenuRenderer : ToolStripProfessionalRenderer
    {
        private readonly ToolStripItem _plainTopLevelItem;
        private readonly bool _darkMode;

        public AppMenuRenderer(ToolStripItem plainTopLevelItem, bool darkMode)
            : base(darkMode ? new DarkColorTable() : new ProfessionalColorTable())
        {
            _plainTopLevelItem = plainTopLevelItem;
            _darkMode = darkMode;
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip is MenuStrip)
            {
                return;
            }

            base.OnRenderToolStripBorder(e);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (ReferenceEquals(e.Item, _plainTopLevelItem) && e.Item.Owner is MenuStrip)
            {
                var isHighlighted = e.Item.Selected || (e.Item is ToolStripMenuItem menuItem && menuItem.Pressed);
                var backgroundColor = isHighlighted
                    ? (_darkMode ? DarkAccentHover : SystemColors.ControlLight)
                    : e.ToolStrip?.BackColor ?? SystemColors.Control;

                var bounds = new Rectangle(Point.Empty, e.Item.Size);
                using var brush = new SolidBrush(backgroundColor);
                e.Graphics.FillRectangle(brush, bounds);

                return;
            }

            base.OnRenderMenuItemBackground(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            if (_darkMode)
            {
                e.ArrowColor = DarkText;
            }

            base.OnRenderArrow(e);
        }
    }

    private sealed class CredentialsDialog : Form
    {
        private readonly TextBox _name = new();
        private readonly ComboBox _sourceType = new();
        private readonly TextBox _server = new();
        private readonly TextBox _user = new();
        private readonly TextBox _pass = new();
        private readonly TextBox _m3u = new();
        private readonly FlowLayoutPanel _tvGuideSourcesPanel = new();
        private readonly List<CheckBox> _tvGuideSourceChecks = [];
        private readonly CheckBox _includeChannels = new() { Text = "TV", Checked = true, AutoSize = true, Margin = new Padding(0, 0, 12, 4) };
        private readonly CheckBox _includeMovies = new() { Text = "Film", Checked = true, AutoSize = true, Margin = new Padding(0, 0, 12, 4) };
        private readonly CheckBox _includeSeries = new() { Text = "Serier", Checked = true, AutoSize = true, Margin = new Padding(0, 0, 12, 4) };
        private readonly Label _serverLabel = new();
        private readonly Label _userLabel = new();
        private readonly Label _passLabel = new();
        private readonly Label _m3uLabel = new();
        private readonly Label _contentLabel = new();
        private readonly FlowLayoutPanel _contentPanel = new();
        private readonly Label _tvGuideSourcesLabel = new();
        private bool _deleteRequested;

        public bool DeleteRequested => _deleteRequested;
        public string ListName => _name.Text.Trim();
        public PlaylistSourceType SourceType => _sourceType.SelectedIndex == 1 ? PlaylistSourceType.M3U : PlaylistSourceType.Xtream;
        public string ServerUrl => _server.Text.Trim();
        public string Username => _user.Text.Trim();
        public string Password => _pass.Text.Trim();
        public string M3uUrl => _m3u.Text.Trim();
        public IReadOnlyList<string> EpgUrls => _tvGuideSourceChecks
            .Where(check => check.Checked)
            .Select(check => check.Tag)
            .OfType<TvGuideSource>()
            .SelectMany(source => source.Urls)
            .Where(url => !string.IsNullOrWhiteSpace(url))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        public bool IncludeChannels => _includeChannels.Checked;
        public bool IncludeMovies => _includeMovies.Checked;
        public bool IncludeSeries => _includeSeries.Checked;

        public CredentialsDialog(PlaylistProfile? existing, DateTimeOffset? playlistExpiry, IReadOnlyList<TvGuideSource> tvGuideSources)
        {
            Text = "Streamingtjeneste";
            Width = 640;
            Height = 560;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;

            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 9, Padding = new Padding(10) };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));

            grid.Controls.Add(new Label { Text = "Type", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            _sourceType.Dock = DockStyle.Fill;
            _sourceType.DropDownStyle = ComboBoxStyle.DropDownList;
            _sourceType.Items.Add("Xtream");
            _sourceType.Items.Add("M3U");
            _sourceType.SelectedIndex = 0;
            grid.Controls.Add(_sourceType, 1, 0);
            grid.Controls.Add(new Label { Text = "Navn", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
            _name.Dock = DockStyle.Fill;
            grid.Controls.Add(_name, 1, 1);
            _contentLabel.Text = "Indhold";
            _contentLabel.Dock = DockStyle.Fill;
            _contentLabel.TextAlign = ContentAlignment.MiddleLeft;
            grid.Controls.Add(_contentLabel, 0, 5);
            _contentPanel.Dock = DockStyle.Fill;
            _contentPanel.FlowDirection = FlowDirection.LeftToRight;
            _contentPanel.WrapContents = false;
            _contentPanel.Margin = Padding.Empty;
            _contentPanel.Padding = new Padding(0, 6, 0, 0);
            _contentPanel.Controls.Add(_includeChannels);
            _contentPanel.Controls.Add(_includeMovies);
            _contentPanel.Controls.Add(_includeSeries);
            grid.Controls.Add(_contentPanel, 1, 5);
            _server.Dock = DockStyle.Fill;
            _user.Dock = DockStyle.Fill;
            _pass.Dock = DockStyle.Fill;
            _m3u.Dock = DockStyle.Fill;
            _serverLabel.Text = "Server URL";
            _serverLabel.Dock = DockStyle.Fill;
            _serverLabel.TextAlign = ContentAlignment.MiddleLeft;
            grid.Controls.Add(_serverLabel, 0, 5);
            grid.Controls.Add(_server, 1, 5);
            _userLabel.Text = "Brugernavn";
            _userLabel.Dock = DockStyle.Fill;
            _userLabel.TextAlign = ContentAlignment.MiddleLeft;
            grid.Controls.Add(_userLabel, 0, 3);
            grid.Controls.Add(_user, 1, 3);
            _passLabel.Text = "Adgangskode";
            _passLabel.Dock = DockStyle.Fill;
            _passLabel.TextAlign = ContentAlignment.MiddleLeft;
            grid.Controls.Add(_passLabel, 0, 4);
            _pass.UseSystemPasswordChar = true;
            grid.Controls.Add(_pass, 1, 4);
            _m3uLabel.Text = "M3U URL";
            _m3uLabel.Dock = DockStyle.Fill;
            _m3uLabel.TextAlign = ContentAlignment.MiddleLeft;
            grid.Controls.Add(_m3uLabel, 0, 3);
            grid.Controls.Add(_m3u, 1, 3);

            _tvGuideSourcesLabel.Text = "TV-Guides";
            _tvGuideSourcesLabel.Dock = DockStyle.Fill;
            _tvGuideSourcesLabel.TextAlign = ContentAlignment.TopLeft;
            _tvGuideSourcesLabel.Padding = new Padding(0, 8, 0, 0);
            grid.Controls.Add(_tvGuideSourcesLabel, 0, 6);
            _tvGuideSourcesPanel.Dock = DockStyle.Fill;
            _tvGuideSourcesPanel.AutoScroll = true;
            _tvGuideSourcesPanel.FlowDirection = FlowDirection.TopDown;
            _tvGuideSourcesPanel.WrapContents = false;
            _tvGuideSourcesPanel.Margin = Padding.Empty;
            _tvGuideSourcesPanel.Padding = new Padding(0, 6, 0, 0);
            foreach (var source in tvGuideSources.OrderBy(source => source.Name, StringComparer.OrdinalIgnoreCase))
            {
                var check = new CheckBox { Text = source.Name, Tag = source, AutoSize = true, Margin = new Padding(0, 0, 12, 4) };
                _tvGuideSourceChecks.Add(check);
                _tvGuideSourcesPanel.Controls.Add(check);
            }
            if (_tvGuideSourceChecks.Count == 0)
            {
                _tvGuideSourcesPanel.Enabled = false;
            }
            grid.Controls.Add(_tvGuideSourcesPanel, 1, 6);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 8, 0, 0) };
            var ok = new Button { Text = "Gem", DialogResult = DialogResult.OK, Width = 90 };
            var cancel = new Button { Text = "Annuller", DialogResult = DialogResult.Cancel, Width = 90 };
            buttons.Controls.Add(ok);
            buttons.Controls.Add(cancel);
            if (existing is not null)
            {
                var delete = new Button { Text = "Slet", DialogResult = DialogResult.Abort, AutoSize = true };
                delete.Click += (_, _) => _deleteRequested = true;
                buttons.Controls.Add(delete);
            }
            grid.Controls.Add(buttons, 1, 7);

            var expiryText = playlistExpiry.HasValue
                ? MainForm.FormatExpiryDate(playlistExpiry.Value)
                : existing is null
                    ? "Hentes efter gem"
                    : existing.SourceType == PlaylistSourceType.M3U
                        ? "Ikke relevant"
                        : "Kunne ikke hentes";
            var expiryLabel = new Label
            {
                Text = $"Udløber: {expiryText}",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight
            };
            grid.Controls.Add(expiryLabel, 1, 8);

            Controls.Add(grid);
            AcceptButton = ok;
            CancelButton = cancel;
            FormClosing += (_, e) =>
            {
                if (DialogResult == DialogResult.OK && !IncludeChannels && !IncludeMovies && !IncludeSeries)
                {
                    ShowAppMessage("Vælg mindst én indholdstype: TV, Film eller Serier.", "Streamingtjeneste", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    e.Cancel = true;
                }
            };
            _sourceType.SelectedIndexChanged += (_, _) => UpdateSourceFields();

            if (existing is not null)
            {
                _name.Text = existing.Name;
                _sourceType.SelectedIndex = existing.SourceType == PlaylistSourceType.M3U ? 1 : 0;
                _server.Text = existing.ServerUrl;
                _user.Text = existing.Username;
                _pass.Text = existing.Password;
                _m3u.Text = existing.M3uUrl;
                var selectedUrls = new HashSet<string>(existing.EpgUrls, StringComparer.OrdinalIgnoreCase);
                foreach (var check in _tvGuideSourceChecks)
                {
                    if (check.Tag is TvGuideSource source && source.Urls.Any(selectedUrls.Contains))
                    {
                        check.Checked = true;
                    }
                }
                _includeChannels.Checked = existing.IncludeChannels;
                _includeMovies.Checked = existing.IncludeMovies;
                _includeSeries.Checked = existing.IncludeSeries;
            }

            UpdateSourceFields();
        }

        private void UpdateSourceFields()
        {
            var isXtream = SourceType == PlaylistSourceType.Xtream;
            SetSourceFieldRow(_userLabel, _user, isXtream ? 2 : 3);
            SetSourceFieldRow(_passLabel, _pass, isXtream ? 3 : 4);
            SetSourceFieldRow(_serverLabel, _server, isXtream ? 4 : 5);
            SetSourceFieldRow(_m3uLabel, _m3u, 2);
            SetSourceFieldRow(_contentLabel, _contentPanel, isXtream ? 5 : 3);
            SetSourceFieldRow(_tvGuideSourcesLabel, _tvGuideSourcesPanel, isXtream ? 6 : 4);
            if (_tvGuideSourcesPanel.Parent is TableLayoutPanel layout)
            {
                layout.RowStyles[4].SizeType = isXtream ? SizeType.Absolute : SizeType.Percent;
                layout.RowStyles[4].Height = isXtream ? 38 : 100;
                layout.RowStyles[5].SizeType = SizeType.Absolute;
                layout.RowStyles[5].Height = isXtream ? 38 : 0;
                layout.RowStyles[6].SizeType = isXtream ? SizeType.Percent : SizeType.Absolute;
                layout.RowStyles[6].Height = isXtream ? 100 : 0;
            }

            _server.Visible = isXtream;
            _user.Visible = isXtream;
            _pass.Visible = isXtream;
            _serverLabel.Visible = isXtream;
            _userLabel.Visible = isXtream;
            _passLabel.Visible = isXtream;
            _m3u.Visible = !isXtream;
            _m3uLabel.Visible = !isXtream;
        }

        private static void SetSourceFieldRow(Control label, Control field, int row)
        {
            if (label.Parent is TableLayoutPanel labelLayout)
            {
                labelLayout.SetRow(label, row);
            }

            if (field.Parent is TableLayoutPanel fieldLayout)
            {
                fieldLayout.SetRow(field, row);
            }
        }
    }

    private sealed class TvGuideSourceDialog : Form
    {
        private readonly TextBox _name = new();
        private readonly TextBox _url = new();

        public string SourceName => _name.Text.Trim();
        public string SourceUrl => _url.Text.Trim();

        public TvGuideSourceDialog()
            : this(null)
        {
        }

        public TvGuideSourceDialog(TvGuideSource? existing)
        {
            Text = existing is null ? "Tilføj TV-Guide" : "Redigér TV-Guide";
            Width = 560;
            Height = 220;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;

            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(10) };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));

            grid.Controls.Add(new Label { Text = "Navn", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            _name.Text = existing?.Name ?? string.Empty;
            _name.Dock = DockStyle.Fill;
            grid.Controls.Add(_name, 1, 0);

            grid.Controls.Add(new Label { Text = "TV-Guide-link", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
            _url.Text = existing?.Urls.FirstOrDefault() ?? string.Empty;
            _url.Dock = DockStyle.Fill;
            grid.Controls.Add(_url, 1, 1);

            var help = new Label
            {
                Text = "Indsæt ét TV-Guide-link og tryk Gem.",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.TopLeft
            };
            grid.Controls.Add(help, 1, 2);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 8, 0, 0) };
            var ok = new Button { Text = "Gem", DialogResult = DialogResult.OK, Width = 90 };
            var cancel = new Button { Text = "Annuller", DialogResult = DialogResult.Cancel, Width = 90 };
            buttons.Controls.Add(ok);
            buttons.Controls.Add(cancel);
            grid.Controls.Add(buttons, 1, 3);

            Controls.Add(grid);
            AcceptButton = ok;
            CancelButton = cancel;
            FormClosing += (_, e) =>
            {
                if (DialogResult != DialogResult.OK)
                {
                    return;
                }

                if (string.IsNullOrWhiteSpace(SourceName))
                {
                    ShowAppMessage("Indtast et navn til TV-Guiden.", "TV-Guide", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    e.Cancel = true;
                    return;
                }

                if (string.IsNullOrWhiteSpace(SourceUrl))
                {
                    ShowAppMessage("Indsæt ét TV-Guide-link.", "TV-Guide", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    e.Cancel = true;
                }
            };
        }
    }

    private sealed class TvGuideSourceManagerDialog : Form
    {
        private readonly ListBox _sourcesList = new();
        private readonly Button _editButton = new();
        private readonly Button _deleteButton = new();
        private readonly List<TvGuideSourceEditItem> _sources;
        private readonly IReadOnlyList<TvGuideSource> _originalSources;
        private readonly Func<string, string, DialogResult>? _confirmDelete;
        private readonly Action<Form>? _prepareEditDialog;

        public IReadOnlyList<TvGuideSource> Sources => _sources.Select(item => item.Source).ToList();
        public IReadOnlyDictionary<string, string> UrlReplacements => _sources
            .Where(item => !string.IsNullOrWhiteSpace(item.OriginalUrl)
                && !string.Equals(item.OriginalUrl, item.Source.Urls.FirstOrDefault(), StringComparison.OrdinalIgnoreCase))
            .ToDictionary(item => item.OriginalUrl!, item => item.Source.Urls.First(), StringComparer.OrdinalIgnoreCase);
        public IReadOnlySet<string> RemovedUrls
        {
            get
            {
                var remainingOriginalUrls = _sources
                    .Select(item => item.OriginalUrl)
                    .Where(url => !string.IsNullOrWhiteSpace(url))
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                return _originalSources
                    .Select(source => source.Urls.FirstOrDefault())
                    .Where(url => !string.IsNullOrWhiteSpace(url) && !remainingOriginalUrls.Contains(url))
                    .Select(url => url!)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
            }
        }

        public TvGuideSourceManagerDialog(
            IReadOnlyList<TvGuideSource> sources,
            Func<string, string, DialogResult>? confirmDelete = null,
            Action<Form>? prepareEditDialog = null)
        {
            _originalSources = sources.ToList();
            _confirmDelete = confirmDelete;
            _prepareEditDialog = prepareEditDialog;
            _sources = sources
                .Select(source => new TvGuideSourceEditItem(source))
                .ToList();

            Text = "Redigér TV-Guide";
            Width = 620;
            Height = 420;
            MinimumSize = new Size(520, 320);
            StartPosition = FormStartPosition.CenterParent;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(12) };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));

            root.Controls.Add(new Label
            {
                Text = "Vælg en TV-Guide for at redigere eller slette den.",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);

            _sourcesList.Dock = DockStyle.Fill;
            _sourcesList.HorizontalScrollbar = true;
            _sourcesList.SelectedIndexChanged += (_, _) => UpdateButtonState();
            root.Controls.Add(_sourcesList, 0, 1);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 10, 0, 0) };
            var close = new Button { Text = "Gem", DialogResult = DialogResult.OK, Width = 90 };
            var cancel = new Button { Text = "Annuller", DialogResult = DialogResult.Cancel, Width = 90 };
            _deleteButton.Text = "Slet";
            _deleteButton.Width = 90;
            _deleteButton.Click += (_, _) => DeleteSelectedSource();
            _editButton.Text = "Redigér";
            _editButton.Width = 90;
            _editButton.Click += (_, _) => EditSelectedSource();
            buttons.Controls.Add(close);
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(_deleteButton);
            buttons.Controls.Add(_editButton);
            root.Controls.Add(buttons, 0, 2);

            Controls.Add(root);
            AcceptButton = close;
            CancelButton = cancel;
            RefreshSourceList();
        }

        private void RefreshSourceList()
        {
            var selectedIndex = Math.Max(0, _sourcesList.SelectedIndex);
            _sourcesList.Items.Clear();
            foreach (var item in _sources)
            {
                var source = item.Source;
                var url = source.Urls.FirstOrDefault() ?? string.Empty;
                _sourcesList.Items.Add($"{source.Name} - {url}");
            }

            if (_sourcesList.Items.Count > 0)
            {
                _sourcesList.SelectedIndex = Math.Min(selectedIndex, _sourcesList.Items.Count - 1);
            }

            UpdateButtonState();
        }

        private void UpdateButtonState()
        {
            var hasSelection = _sourcesList.SelectedIndex >= 0 && _sourcesList.SelectedIndex < _sources.Count;
            _editButton.Enabled = hasSelection;
            _deleteButton.Enabled = hasSelection;
        }

        private void EditSelectedSource()
        {
            var index = _sourcesList.SelectedIndex;
            if (index < 0 || index >= _sources.Count)
            {
                return;
            }

            using var dialog = new TvGuideSourceDialog(_sources[index].Source);
            _prepareEditDialog?.Invoke(dialog);
            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            _sources[index].Source = new TvGuideSource(dialog.SourceName, new[] { dialog.SourceUrl });
            RefreshSourceList();
        }

        private void DeleteSelectedSource()
        {
            var index = _sourcesList.SelectedIndex;
            if (index < 0 || index >= _sources.Count)
            {
                return;
            }

            var result = _confirmDelete?.Invoke(
                $"Vil du slette TV-Guiden '{_sources[index].Source.Name}'?",
                "Slet TV-Guide")
                ?? ShowAppMessage(
                    $"Vil du slette TV-Guiden '{_sources[index].Source.Name}'?",
                    "Slet TV-Guide",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);
            if (result != DialogResult.Yes)
            {
                return;
            }

            _sources.RemoveAt(index);
            RefreshSourceList();
        }

        private sealed class TvGuideSourceEditItem
        {
            public TvGuideSourceEditItem(TvGuideSource source)
            {
                OriginalUrl = source.Urls.FirstOrDefault();
                Source = new TvGuideSource(source.Name, source.Urls.Take(1).ToList());
            }

            public string? OriginalUrl { get; }
            public TvGuideSource Source { get; set; }
        }
    }


}
