import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../../core/widgets/app_components.dart';
import '../application/preparation_controller.dart';
import '../domain/preparation.dart';
import '../../mock_exams/application/mock_exam_controller.dart';
import '../../mock_exams/domain/mock_exam.dart';

class PreparationsScreen extends ConsumerWidget {
  const PreparationsScreen({super.key});
  Future<void> change(
    BuildContext context,
    WidgetRef ref,
    Preparation p,
    String action,
  ) async {
    if (action == 'archive') {
      final ok = await showDialog<bool>(
        context: context,
        builder:
            (context) => AlertDialog(
              title: const Text('Hazırlığı arşivle'),
              content: const Text(
                'Arşivleme veri silmez. Deneme geçmişin korunur; yazmak için hazırlığı geri yükleyebilirsin.',
              ),
              actions: [
                TextButton(
                  onPressed: () => Navigator.pop(context, false),
                  child: const Text('Vazgeç'),
                ),
                FilledButton(
                  onPressed: () => Navigator.pop(context, true),
                  child: const Text('Arşivle'),
                ),
              ],
            ),
      );
      if (ok != true) return;
    }
    final success = await ref
        .read(preparationControllerProvider.notifier)
        .changeState(p.id, action);
    ref.invalidate(preparationDetailProvider(p.id));
    if (context.mounted) {
      if (success && action == 'select') {
        context.go('/home');
      } else if (!success) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text(
              'İşlem tamamlanamadı. Bağlantını kontrol edip tekrar dene.',
            ),
          ),
        );
      }
    }
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final state = ref.watch(preparationsProvider),
        busy = ref.watch(preparationControllerProvider).saving;
    return Scaffold(
      appBar: AppBar(title: const Text('Hazırlıklarım')),
      body: PageBody(
        child: RefreshIndicator(
          onRefresh: () async {
            ref.invalidate(preparationsProvider);
            try {
              await ref.read(preparationsProvider.future);
            } catch (_) {}
          },
          child: state.when(
            loading: () => const AppLoading(),
            error:
                (e, _) => ListView(
                  children: [
                    const Text('Hazırlıklar yüklenemedi.'),
                    TextButton(
                      onPressed: () => ref.invalidate(preparationsProvider),
                      child: const Text('Tekrar dene'),
                    ),
                  ],
                ),
            data:
                (items) => ListView(
                  padding: const EdgeInsets.all(16),
                  children: [
                    FilledButton.icon(
                      onPressed:
                          busy ? null : () => context.push('/preparations/new'),
                      icon: const Icon(Icons.add),
                      label: const Text('Yeni hazırlık'),
                    ),
                    if (items.isEmpty)
                      const Padding(
                        padding: EdgeInsets.all(16),
                        child: Text('Henüz bir hazırlığın yok.'),
                      ),
                    ...items.map(
                      (p) => Card(
                        child: Padding(
                          padding: const EdgeInsets.all(16),
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text(
                                p.exam.name,
                                style: Theme.of(context).textTheme.titleMedium,
                              ),
                              Text(
                                '${p.date.iso} · Hedef ${p.target.turkish} net',
                              ),
                              if (p.profileId != null)
                                PreparationProfileLabel(p),
                              Text(
                                p.isArchived
                                    ? 'Arşivlenmiş'
                                    : p.isSelected
                                    ? 'Seçili hazırlık'
                                    : 'Saklanan hazırlık',
                              ),
                              if (!p.canCreateMock && !p.isArchived) ...[
                                const Text(
                                  'Bu hazırlık için sınav türü veya profil seçimini tamamlamalısın. Eski geçmişin korunacak.',
                                ),
                                TextButton(
                                  onPressed:
                                      () => context.push('/preparations/new'),
                                  child: const Text('Yeni sınav türünü seç'),
                                ),
                              ],
                              Wrap(
                                spacing: 8,
                                children: [
                                  if (!p.isArchived)
                                    TextButton(
                                      onPressed:
                                          busy
                                              ? null
                                              : () => change(
                                                context,
                                                ref,
                                                p,
                                                'select',
                                              ),
                                      child: const Text('Seç'),
                                    ),
                                  if (!p.isArchived)
                                    TextButton(
                                      onPressed:
                                          busy
                                              ? null
                                              : () => context.push(
                                                '/goal/edit',
                                                extra: p,
                                              ),
                                      child: const Text('Hedefi düzenle'),
                                    ),
                                  TextButton(
                                    onPressed:
                                        () => context.push(
                                          '/preparations/${p.id}/history',
                                        ),
                                    child: const Text('Deneme geçmişi'),
                                  ),
                                  TextButton(
                                    onPressed:
                                        busy
                                            ? null
                                            : () => change(
                                              context,
                                              ref,
                                              p,
                                              p.isArchived
                                                  ? 'restore'
                                                  : 'archive',
                                            ),
                                    child: Text(
                                      p.isArchived ? 'Geri yükle' : 'Arşivle',
                                    ),
                                  ),
                                ],
                              ),
                            ],
                          ),
                        ),
                      ),
                    ),
                  ],
                ),
          ),
        ),
      ),
    );
  }
}

class PreparationHistoryScreen extends ConsumerStatefulWidget {
  const PreparationHistoryScreen(this.id, {super.key});
  final String id;
  @override
  ConsumerState<PreparationHistoryScreen> createState() =>
      _PreparationHistoryScreenState();
}

class _PreparationHistoryScreenState
    extends ConsumerState<PreparationHistoryScreen> {
  int page = 1;
  @override
  Widget build(BuildContext context) {
    final data = ref.watch(preparationHistoryProvider((widget.id, page)));
    return Scaffold(
      appBar: AppBar(title: const Text('Hazırlığın deneme geçmişi')),
      body: PageBody(
        child: data.when(
          loading: () => const AppLoading(),
          error:
              (e, _) => Center(
                child: TextButton(
                  onPressed:
                      () => ref.invalidate(
                        preparationHistoryProvider((widget.id, page)),
                      ),
                  child: const Text('Yüklenemedi. Tekrar dene'),
                ),
              ),
          data:
              (result) => ListView(
                padding: const EdgeInsets.all(16),
                children: [
                  if (result.items.isEmpty)
                    const Text('Bu hazırlıkta henüz deneme yok.'),
                  ...result.items.map(
                    (m) => ListTile(
                      title: Text(m.name),
                      subtitle: Text(
                        '${m.date.iso} · ${displayNet(m.totalNet)} net',
                      ),
                      onTap: () => context.push('/mock-exams/${m.id}'),
                    ),
                  ),
                  Wrap(
                    children: [
                      if (page > 1)
                        TextButton(
                          onPressed: () => setState(() => page--),
                          child: const Text('Önceki'),
                        ),
                      if (page < result.totalPages)
                        TextButton(
                          onPressed: () => setState(() => page++),
                          child: const Text('Sonraki'),
                        ),
                    ],
                  ),
                ],
              ),
        ),
      ),
    );
  }
}

// Identity stays on the preparation; names come from the server catalogue.
class PreparationProfileLabel extends ConsumerWidget {
  const PreparationProfileLabel(this.preparation, {super.key});
  final Preparation preparation;
  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final profiles = ref.watch(examProfilesProvider(preparation.exam.id));
    return profiles.when(
      loading: () => const Text('Alan / dil yükleniyor…'),
      error:
          (_, _) => TextButton(
            onPressed:
                () => ref.invalidate(examProfilesProvider(preparation.exam.id)),
            child: const Text('Alan / dili yeniden yükle'),
          ),
      data: (items) {
        final matches = items.where((p) => p.id == preparation.profileId);
        return Text(matches.isEmpty ? 'Tarihsel profil' : matches.first.name);
      },
    );
  }
}
