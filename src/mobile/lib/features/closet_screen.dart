import 'dart:typed_data';

import 'package:material_ui/material_ui.dart';
import 'package:image_picker/image_picker.dart';
import 'package:wiseclothes/core/api_exception.dart';
import 'package:wiseclothes/core/api_client.dart';
import 'package:wiseclothes/core/app_strings.dart';
import 'package:wiseclothes/core/models.dart';
import 'package:wiseclothes/widgets/item_image.dart';
import 'package:wiseclothes/widgets/tags_form.dart';

/// Digital closet: scan uploads with async AI tagging + polling, the
/// confirm/correct step for suggested tags, manual entry, and deletion.
class ClosetScreen extends StatefulWidget {
  /// Creates the closet screen.
  const ClosetScreen({
    required this.api,
    required this.strings,
    super.key,
  });

  /// API client.
  final ApiClient api;

  /// Localization bundle.
  final AppStrings strings;

  @override
  State<ClosetScreen> createState() => _ClosetScreenState();
}

class _ClosetScreenState extends State<ClosetScreen> {
  List<ClosetItem> _items = <ClosetItem>[];
  MeterSummary? _meters;
  bool _loading = true;
  bool _unconfirmedOnly = false;
  String? _error;
  String? _scanMessage;
  bool _needsRetake = false;
  bool _disposed = false;

  @override
  void initState() {
    super.initState();
    _reload();
  }

  @override
  void dispose() {
    _disposed = true;
    super.dispose();
  }

  String _message(Object error) {
    if (error is ApiException) {
      return widget.strings.code(error.code);
    }
    return widget.strings.code('validation_failed');
  }

  Future<void> _reload() async {
    try {
      final List<ClosetItem> items = await widget.api.listItems(
        unconfirmedOnly: _unconfirmedOnly,
      );
      final MeterSummary meters = await widget.api.meters();
      if (_disposed || !mounted) {
        return;
      }
      setState(() {
        _items = items;
        _meters = meters;
        _loading = false;
        _error = null;
      });
    } on ApiException catch (error) {
      if (!_disposed && mounted) {
        setState(() {
          _loading = false;
          _error = _message(error);
        });
      }
    } on Exception catch (error) {
      if (!_disposed && mounted) {
        setState(() {
          _loading = false;
          _error = _message(error);
        });
      }
    }
  }

  Future<void> _pickAndScan(ImageSource source) async {
    final ImagePicker picker = ImagePicker();
    final XFile? picked = await picker.pickImage(
      source: source,
      maxWidth: 1600,
      maxHeight: 1600,
      imageQuality: 85,
    );
    if (picked == null || _disposed || !mounted) {
      return;
    }
    final Uint8List bytes = await picked.readAsBytes();
    setState(() {
      _scanMessage = widget.strings.t('awaitingTags');
      _needsRetake = false;
      _error = null;
    });
    try {
      final String scanJobId = await widget.api.createScan(bytes, picked.name);
      await _pollScan(scanJobId, 0);
    } on ApiException catch (error) {
      if (!_disposed && mounted) {
        setState(() {
          _scanMessage = null;
          _error = _message(error);
        });
      }
    } on Exception catch (error) {
      if (!_disposed && mounted) {
        setState(() {
          _scanMessage = null;
          _error = _message(error);
        });
      }
    }
  }

  Future<void> _pollScan(String scanJobId, int attempt) async {
    final ScanStatus status = await widget.api.getScan(scanJobId);
    if (_disposed || !mounted) {
      return;
    }
    if (status.status == 'Tagged') {
      setState(() => _scanMessage = null);
      await _reload();
      return;
    }
    if (status.status == 'NeedsRetake') {
      setState(() {
        _scanMessage = null;
        _needsRetake = true;
      });
      await _reload();
      return;
    }
    if (status.status == 'Failed' || attempt >= 40) {
      setState(() {
        _scanMessage = null;
        _error = status.errorCode == null
            ? widget.strings.code('validation_failed')
            : widget.strings.code(status.errorCode!);
      });
      return;
    }
    await Future<void>.delayed(const Duration(milliseconds: 1500));
    if (_disposed || !mounted) {
      return;
    }
    await _pollScan(scanJobId, attempt + 1);
  }

  Future<void> _confirm(ClosetItem item) async {
    final Map<String, Object?>? tags = await showTagsDialog(
      context,
      widget.strings,
      initial: item,
      defaultSizeSystem: widget.api.profile?.defaultSizeSystem ?? 'US',
    );
    if (tags == null || !mounted) {
      return;
    }
    try {
      await widget.api.updateItemTags(item.id, tags);
      await _reload();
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

  Future<void> _createManual() async {
    final Map<String, Object?>? tags = await showTagsDialog(
      context,
      widget.strings,
      defaultSizeSystem: widget.api.profile?.defaultSizeSystem ?? 'US',
    );
    if (tags == null || !mounted) {
      return;
    }
    try {
      await widget.api.createItem(tags);
      await _reload();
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

  Future<void> _delete(ClosetItem item) async {
    try {
      await widget.api.deleteItem(item.id);
      await _reload();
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
    final MeterSummary? meters = _meters;
    return RefreshIndicator(
      onRefresh: _reload,
      child: ListView(
        padding: const EdgeInsets.all(16),
        children: <Widget>[
          Text(
            strings.t('uploadPhoto'),
            style: Theme.of(context).textTheme.titleLarge,
          ),
          const SizedBox(height: 8),
          Wrap(
            spacing: 8,
            children: <Widget>[
              FilledButton.icon(
                onPressed: () => _pickAndScan(ImageSource.camera),
                icon: const Icon(Icons.photo_camera),
                label: Text(strings.t('camera')),
              ),
              FilledButton.tonalIcon(
                onPressed: () => _pickAndScan(ImageSource.gallery),
                icon: const Icon(Icons.photo_library),
                label: Text(strings.t('gallery')),
              ),
              OutlinedButton(
                onPressed: _createManual,
                child: Text(strings.t('addManually')),
              ),
            ],
          ),
          if (_scanMessage != null) ...<Widget>[
            const SizedBox(height: 8),
            Text(_scanMessage!),
          ],
          if (_needsRetake)
            Padding(
              padding: const EdgeInsets.only(top: 8),
              child: Text(
                strings.t('needsRetake'),
                style: TextStyle(color: Theme.of(context).colorScheme.error),
              ),
            ),
          if (_error != null)
            Padding(
              padding: const EdgeInsets.only(top: 8),
              child: Text(
                _error!,
                style: TextStyle(color: Theme.of(context).colorScheme.error),
              ),
            ),
          if (meters != null) ...<Widget>[
            const SizedBox(height: 12),
            Wrap(
              spacing: 6,
              runSpacing: 4,
              children: <Widget>[
                Chip(
                  label: Text(
                    '${strings.t('metersScans')}: ${meters.scansUsedThisMonth}/${meters.scansLimitPerMonth}',
                  ),
                ),
                Chip(
                  label: Text(
                    '${strings.t('metersCloset')}: ${meters.closetItemCount}/${meters.closetLimit}',
                  ),
                ),
                if (!meters.isPremium)
                  Chip(
                    label: Text(
                      '${strings.t('metersGenerations')}: ${meters.generationsUsedThisWeek}/${meters.generationsLimitThisWeek}',
                    ),
                  )
                else
                  Chip(label: Text(strings.t('metersPremium'))),
              ],
            ),
          ],
          const SizedBox(height: 12),
          SwitchListTile(
            title: Text(strings.t('tapToConfirm')),
            value: _unconfirmedOnly,
            onChanged: (bool value) {
              setState(() => _unconfirmedOnly = value);
              _reload();
            },
          ),
          if (_loading)
            const Padding(
              padding: EdgeInsets.all(24),
              child: Center(child: CircularProgressIndicator()),
            )
          else if (_items.isEmpty)
            Padding(
              padding: const EdgeInsets.all(16),
              child: Text(strings.t('noItems')),
            )
          else
            GridView.builder(
              shrinkWrap: true,
              physics: const NeverScrollableScrollPhysics(),
              gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
                crossAxisCount: 2,
                mainAxisSpacing: 10,
                crossAxisSpacing: 10,
                childAspectRatio: 0.72,
              ),
              itemCount: _items.length,
              itemBuilder: (BuildContext context, int index) {
                final ClosetItem item = _items[index];
                return Card(
                  child: Padding(
                    padding: const EdgeInsets.all(8),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.stretch,
                      children: <Widget>[
                        AuthenticatedItemImage(
                          url: item.imageUrl('thumbnail') ??
                              item.imageUrl('original'),
                          placeholder: strings.code(item.category),
                          api: widget.api,
                        ),
                        const SizedBox(height: 6),
                        Text(
                          '${strings.code(item.category)} · ${strings.code(item.color)}',
                          style: Theme.of(context).textTheme.titleSmall,
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                        ),
                        Text(
                          '${strings.code(item.pattern)} · ${strings.code(item.season)}'
                          '${item.sizeLabel == null ? '' : ' · ${item.sizeLabel} ${strings.code(item.sizeSystem)}'}',
                          style: Theme.of(context).textTheme.bodySmall,
                          maxLines: 2,
                          overflow: TextOverflow.ellipsis,
                        ),
                        if (item.hasUnconfirmedTags)
                          FilledButton(
                            onPressed: () => _confirm(item),
                            child: Text(strings.t('confirmTags')),
                          ),
                        TextButton(
                          onPressed: () => _delete(item),
                          child: Text(strings.t('deleteItem')),
                        ),
                      ],
                    ),
                  ),
                );
              },
            ),
        ],
      ),
    );
  }
}
