import 'package:material_ui/material_ui.dart';
import 'package:wiseclothes/core/api_exception.dart';
import 'package:wiseclothes/core/api_client.dart';
import 'package:wiseclothes/core/app_strings.dart';
import 'package:wiseclothes/core/models.dart';
import 'package:wiseclothes/widgets/outfit_card.dart';

/// Community (invite beta, light/read-mostly): published outfits with
/// cutouts only, like/save, and recreate-from-my-closet.
class CommunityScreen extends StatefulWidget {
  /// Creates the community screen.
  const CommunityScreen({
    required this.api,
    required this.strings,
    super.key,
  });

  /// API client.
  final ApiClient api;

  /// Localization bundle.
  final AppStrings strings;

  @override
  State<CommunityScreen> createState() => _CommunityScreenState();
}

class _CommunityScreenState extends State<CommunityScreen> {
  List<CommunityPost> _posts = <CommunityPost>[];
  bool _savedTab = false;
  Outfit? _recreated;
  List<String> _unmatched = <String>[];
  String? _error;

  @override
  void initState() {
    super.initState();
    _reload();
  }

  String _msg(Object error) {
    if (error is ApiException) {
      return widget.strings.code(error.code);
    }
    return widget.strings.code('validation_failed');
  }

  Future<void> _reload() async {
    try {
      final List<CommunityPost> posts = _savedTab
          ? await widget.api.communitySaved()
          : await widget.api.communityFeed();
      if (!mounted) {
        return;
      }
      setState(() {
        _posts = posts;
        _error = null;
      });
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _error = _msg(error));
      }
    } on Exception catch (error) {
      if (mounted) {
        setState(() => _error = _msg(error));
      }
    }
  }

  Future<void> _like(CommunityPost post) async {
    try {
      final int count = await widget.api.toggleLike(post.id);
      if (!mounted) {
        return;
      }
      setState(() {
        _posts = _posts
            .map(
              (CommunityPost entry) =>
                  entry.id == post.id ? entry.withLikeCount(count) : entry,
            )
            .toList(growable: false);
      });
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _error = _msg(error));
      }
    } on Exception catch (error) {
      if (mounted) {
        setState(() => _error = _msg(error));
      }
    }
  }

  Future<void> _save(CommunityPost post) async {
    try {
      final bool active = await widget.api.toggleSave(post.id);
      if (!mounted) {
        return;
      }
      if (_savedTab && !active) {
        setState(() {
          _posts = _posts
              .where((CommunityPost entry) => entry.id != post.id)
              .toList(growable: false);
        });
      }
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _error = _msg(error));
      }
    } on Exception catch (error) {
      if (mounted) {
        setState(() => _error = _msg(error));
      }
    }
  }

  Future<void> _recreate(CommunityPost post) async {
    try {
      final (Outfit outfit, List<String> unmatched) =
          await widget.api.recreatePost(post.id);
      if (!mounted) {
        return;
      }
      setState(() {
        _recreated = outfit;
        _unmatched = unmatched;
      });
    } on ApiException catch (error) {
      if (mounted) {
        setState(() => _error = _msg(error));
      }
    } on Exception catch (error) {
      if (mounted) {
        setState(() => _error = _msg(error));
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final AppStrings strings = widget.strings;
    final Outfit? recreated = _recreated;
    return ListView(
      padding: const EdgeInsets.all(16),
      children: <Widget>[
        SegmentedButton<bool>(
          segments: <ButtonSegment<bool>>[
            ButtonSegment<bool>(
              value: false,
              label: Text(strings.t('feedTab')),
            ),
            ButtonSegment<bool>(
              value: true,
              label: Text(strings.t('savedTab')),
            ),
          ],
          selected: <bool>{_savedTab},
          onSelectionChanged: (Set<bool> selection) {
            setState(() => _savedTab = selection.first);
            _reload();
          },
        ),
        if (_error != null)
          Padding(
            padding: const EdgeInsets.only(top: 8),
            child: Text(
              _error!,
              style: TextStyle(color: Theme.of(context).colorScheme.error),
            ),
          ),
        if (recreated != null) ...<Widget>[
          const SizedBox(height: 12),
          Card(
            child: Padding(
              padding: const EdgeInsets.all(12),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: <Widget>[
                  Text(
                    strings.t('recreate'),
                    style: Theme.of(context).textTheme.titleMedium,
                  ),
                  OutfitCard(
                    outfit: recreated,
                    strings: strings,
                    api: widget.api,
                    temperatureUnit:
                        widget.api.profile?.temperatureUnit ?? 'Fahrenheit',
                  ),
                  if (_unmatched.isNotEmpty)
                    Text(
                      '${strings.t('recreatedUnmatched')}: '
                      '${_unmatched.map(strings.code).join(', ')}',
                    ),
                ],
              ),
            ),
          ),
        ],
        const SizedBox(height: 12),
        for (final CommunityPost post in _posts)
          Card(
            child: Padding(
              padding: const EdgeInsets.all(12),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: <Widget>[
                  Text(
                    post.authorDisplayName,
                    style: Theme.of(context).textTheme.titleSmall,
                  ),
                  if (post.caption != null && post.caption!.isNotEmpty)
                    Text(post.caption!),
                  OutfitCard(
                    outfit: post.outfit,
                    strings: strings,
                    api: widget.api,
                    temperatureUnit:
                        widget.api.profile?.temperatureUnit ?? 'Fahrenheit',
                  ),
                  OverflowBar(
                    alignment: MainAxisAlignment.start,
                    spacing: 8,
                    children: <Widget>[
                      TextButton.icon(
                        onPressed: () => _like(post),
                        icon: const Icon(Icons.favorite_border),
                        label: Text('${strings.t('like')} (${post.likeCount})'),
                      ),
                      TextButton(
                        onPressed: () => _save(post),
                        child: Text(strings.t('savePost')),
                      ),
                      FilledButton(
                        onPressed: () => _recreate(post),
                        child: Text(strings.t('recreate')),
                      ),
                    ],
                  ),
                ],
              ),
            ),
          ),
        if (_posts.isEmpty)
          Padding(
            padding: const EdgeInsets.all(16),
            child: Text(strings.t('noOutfits')),
          ),
      ],
    );
  }
}
