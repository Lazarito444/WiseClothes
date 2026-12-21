import 'package:material_ui/material_ui.dart';
import 'package:sentry_flutter/sentry_flutter.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:wiseclothes/core/api_client.dart';
import 'package:wiseclothes/core/app_strings.dart';
import 'package:wiseclothes/features/auth_screen.dart';
import 'package:wiseclothes/features/calendar_screen.dart';
import 'package:wiseclothes/features/closet_screen.dart';
import 'package:wiseclothes/features/community_screen.dart';
import 'package:wiseclothes/features/outfits_screen.dart';
import 'package:wiseclothes/features/profile_screen.dart';

/// Sentry DSN injected at build time (--dart-define=SENTRY_DSN=...).
const String sentryDsn = String.fromEnvironment('SENTRY_DSN');

/// WiseClothes mobile entry point; crash reporting only starts when a DSN
/// is configured, so local runs never send anything.
Future<void> main() async {
  if (sentryDsn.isEmpty) {
    runApp(const WiseClothesApp());
    return;
  }

  await SentryFlutter.init(
    (SentryFlutterOptions options) {
      options.dsn = sentryDsn;
      options.tracesSampleRate = 0.1;
    },
    appRunner: () => runApp(const WiseClothesApp()),
  );
}

/// Root widget: owns the API client + locale, gates auth, and hosts the
/// five-section bottom navigation (Closet, Outfits, Calendar, Community,
/// Profile).
class WiseClothesApp extends StatefulWidget {
  /// Creates the root application widget.
  const WiseClothesApp({super.key});

  @override
  State<WiseClothesApp> createState() => _WiseClothesAppState();
}

class _WiseClothesAppState extends State<WiseClothesApp> {
  final ApiClient _api = ApiClient();
  String _locale = 'en-US';
  bool _ready = false;
  bool _signedIn = false;
  int _tab = 0;

  @override
  void initState() {
    super.initState();
    _bootstrap();
  }

  Future<void> _bootstrap() async {
    await _api.init();
    final SharedPreferences prefs = await SharedPreferences.getInstance();
    String locale = normalizeLocale(
      prefs.getString('wc.locale') ??
          WidgetsBinding.instance.platformDispatcher.locale.toString(),
    );
    bool signedIn = _api.isAuthenticated;
    if (signedIn) {
      try {
        final profile = await _api.me();
        locale = normalizeLocale(profile.locale);
      } on Exception {
        signedIn = _api.isAuthenticated;
      }
    }
    if (!mounted) {
      return;
    }
    setState(() {
      _locale = locale;
      _signedIn = signedIn;
      _ready = true;
    });
  }

  Future<void> _onSignedIn() async {
    String locale = _locale;
    try {
      final profile = await _api.me();
      locale = normalizeLocale(profile.locale);
    } on Exception {
      locale = _locale;
    }
    if (!mounted) {
      return;
    }
    setState(() {
      _locale = locale;
      _signedIn = true;
    });
  }

  void _onLocaleChanged(String locale) {
    setState(() => _locale = normalizeLocale(locale));
  }

  void _onSignedOut() {
    setState(() {
      _signedIn = false;
      _tab = 0;
    });
  }

  @override
  Widget build(BuildContext context) {
    final AppStrings strings = AppStrings(_locale);
    final ThemeData theme = ThemeData(
      colorScheme: ColorScheme.fromSeed(
        seedColor: const Color(0xFFB3541E),
        brightness: Brightness.light,
      ),
      scaffoldBackgroundColor: const Color(0xFFFAF6EF),
      useMaterial3: true,
    );

    Widget home;
    if (!_ready) {
      home = const Scaffold(
        body: Center(child: CircularProgressIndicator()),
      );
    } else if (!_signedIn) {
      home = AuthScreen(
        api: _api,
        strings: strings,
        onSignedIn: _onSignedIn,
      );
    } else {
      home = Scaffold(
        appBar: AppBar(title: Text(strings.t('appTitle'))),
        body: IndexedStack(
          index: _tab,
          children: <Widget>[
            ClosetScreen(api: _api, strings: strings),
            OutfitsScreen(api: _api, strings: strings),
            CalendarScreen(api: _api, strings: strings),
            CommunityScreen(api: _api, strings: strings),
            ProfileScreen(
              api: _api,
              strings: strings,
              onLocaleChanged: _onLocaleChanged,
              onSignedOut: _onSignedOut,
            ),
          ],
        ),
        bottomNavigationBar: NavigationBar(
          selectedIndex: _tab,
          onDestinationSelected: (int index) {
            setState(() => _tab = index);
          },
          destinations: <Widget>[
            NavigationDestination(
              icon: const Icon(Icons.checkroom),
              label: strings.t('navCloset'),
            ),
            NavigationDestination(
              icon: const Icon(Icons.checkroom_outlined),
              label: strings.t('navOutfits'),
            ),
            NavigationDestination(
              icon: const Icon(Icons.calendar_month),
              label: strings.t('navCalendar'),
            ),
            NavigationDestination(
              icon: const Icon(Icons.groups),
              label: strings.t('navCommunity'),
            ),
            NavigationDestination(
              icon: const Icon(Icons.person),
              label: strings.t('navProfile'),
            ),
          ],
        ),
      );
    }

    return MaterialApp(
      title: 'WiseClothes',
      theme: theme,
      home: home,
    );
  }
}
