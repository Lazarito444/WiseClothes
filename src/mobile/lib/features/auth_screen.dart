import 'package:material_ui/material_ui.dart';
import 'package:flutter/services.dart';
import 'package:wiseclothes/core/api_exception.dart';
import 'package:wiseclothes/core/api_client.dart';
import 'package:wiseclothes/core/app_strings.dart';

/// Sign-in / registration screen shown without a session.
class AuthScreen extends StatefulWidget {
  /// Creates the auth screen.
  const AuthScreen({
    required this.api,
    required this.strings,
    required this.onSignedIn,
    super.key,
  });

  /// API client.
  final ApiClient api;

  /// Localization bundle.
  final AppStrings strings;

  /// Called after a successful sign-in/registration.
  final VoidCallback onSignedIn;

  @override
  State<AuthScreen> createState() => _AuthScreenState();
}

class _AuthScreenState extends State<AuthScreen> {
  final TextEditingController _email = TextEditingController();
  final TextEditingController _password = TextEditingController();
  final TextEditingController _displayName = TextEditingController();
  final TextEditingController _inviteCode = TextEditingController();
  bool _registerMode = false;
  bool _busy = false;
  String? _error;
  String _locale = 'en-US';

  @override
  void dispose() {
    _email.dispose();
    _password.dispose();
    _displayName.dispose();
    _inviteCode.dispose();
    super.dispose();
  }

  String _message(Object error) {
    if (error is ApiException) {
      return widget.strings.code(error.code);
    }
    return widget.strings.code('validation_failed');
  }

  Future<void> _submit() async {
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      if (_registerMode) {
        String timeZone = 'UTC';
        try {
          final MethodChannel channel =
              const MethodChannel('wiseclothes/timezone');
          timeZone =
              await channel.invokeMethod<String>('getLocalTimezone') ?? 'UTC';
        } on Exception {
          timeZone = 'UTC';
        }
        await widget.api.register(<String, Object?>{
          'email': _email.text.trim(),
          'password': _password.text,
          'displayName': _displayName.text.trim(),
          'locale': _locale,
          'timeZoneId': timeZone,
          'inviteCode': _inviteCode.text.trim().isEmpty
              ? null
              : _inviteCode.text.trim(),
        });
      } else {
        await widget.api.login(_email.text.trim(), _password.text);
      }
      if (mounted) {
        widget.onSignedIn();
      }
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _error = _message(error));
      }
    } on Exception catch (error) {
      if (mounted) {
        setState(() => _error = _message(error));
      }
    } finally {
      if (mounted) {
        setState(() => _busy = false);
      }
    }
  }

  Future<void> _forgotPassword() async {
    final TextEditingController email = TextEditingController(text: _email.text.trim());
    final bool? send = await showDialog<bool>(
      context: context,
      builder: (BuildContext context) => AlertDialog(
        title: Text(widget.strings.t('forgotPassword')),
        content: TextField(
          controller: email,
          keyboardType: TextInputType.emailAddress,
          decoration: InputDecoration(
            labelText: widget.strings.t('email'),
            border: const OutlineInputBorder(),
          ),
        ),
        actions: <Widget>[
          TextButton(
            onPressed: () => Navigator.of(context).pop(false),
            child: Text(widget.strings.t('cancel')),
          ),
          FilledButton(
            onPressed: () => Navigator.of(context).pop(true),
            child: Text(widget.strings.t('sendResetLink')),
          ),
        ],
      ),
    );
    final String address = email.text.trim();
    email.dispose();
    if (send != true || !mounted) {
      return;
    }
    try {
      await widget.api.forgotPassword(address);
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text(widget.strings.t('forgotSent'))),
        );
      }
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _error = _message(error));
      }
    } on Exception catch (error) {
      if (mounted) {
        setState(() => _error = _message(error));
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final AppStrings strings = widget.strings;
    return Scaffold(
      body: SafeArea(
        child: SingleChildScrollView(
          padding: const EdgeInsets.all(24),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: <Widget>[
              const SizedBox(height: 32),
              Text(
                strings.t('appTitle'),
                style: Theme.of(context).textTheme.headlineMedium,
                textAlign: TextAlign.center,
              ),
              const SizedBox(height: 24),
              if (_registerMode)
                TextField(
                  controller: _displayName,
                  decoration: InputDecoration(
                    labelText: strings.t('displayName'),
                    border: const OutlineInputBorder(),
                  ),
                ),
              if (_registerMode) const SizedBox(height: 12),
              TextField(
                controller: _email,
                keyboardType: TextInputType.emailAddress,
                decoration: InputDecoration(
                  labelText: strings.t('email'),
                  border: const OutlineInputBorder(),
                ),
              ),
              const SizedBox(height: 12),
              TextField(
                controller: _password,
                obscureText: true,
                decoration: InputDecoration(
                  labelText: strings.t('password'),
                  border: const OutlineInputBorder(),
                ),
              ),
              if (_registerMode) const SizedBox(height: 12),
              if (_registerMode)
                TextField(
                  controller: _inviteCode,
                  decoration: InputDecoration(
                    labelText: strings.t('inviteCodeOptional'),
                    border: const OutlineInputBorder(),
                  ),
                ),
              if (_registerMode) const SizedBox(height: 12),
              if (_registerMode)
                DropdownButtonFormField<String>(
                  initialValue: _locale,
                  decoration: InputDecoration(
                    labelText: strings.t('language'),
                    border: const OutlineInputBorder(),
                  ),
                  items: const <String>['en-US', 'es', 'pt-BR']
                      .map(
                        (String option) => DropdownMenuItem<String>(
                          value: option,
                          child: Text(option),
                        ),
                      )
                      .toList(growable: false),
                  onChanged: (String? next) {
                    if (next != null) {
                      setState(() => _locale = next);
                    }
                  },
                ),
              if (_error != null) ...<Widget>[
                const SizedBox(height: 12),
                Text(
                  _error!,
                  style: TextStyle(color: Theme.of(context).colorScheme.error),
                ),
              ],
              const SizedBox(height: 20),
              FilledButton(
                onPressed: _busy ? null : _submit,
                child: Text(
                  _registerMode ? strings.t('register') : strings.t('login'),
                ),
              ),
              TextButton(
                onPressed: () => setState(() => _registerMode = !_registerMode),
                child: Text(
                  _registerMode
                      ? strings.t('haveAccount')
                      : strings.t('noAccount'),
                ),
              ),
              if (!_registerMode)
                TextButton(
                  onPressed: _forgotPassword,
                  child: Text(strings.t('forgotPassword')),
                ),
            ],
          ),
        ),
      ),
    );
  }
}
