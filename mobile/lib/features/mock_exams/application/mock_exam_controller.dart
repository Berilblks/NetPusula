import '../../statistics/application/statistics_provider.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../dashboard/application/dashboard_provider.dart';
import '../../auth/application/auth_controller.dart';
import '../../preparation/application/preparation_controller.dart';
import '../../preparation/domain/preparation.dart';
import '../data/mock_exam_repository.dart';
import '../domain/mock_exam.dart';

final mockRepositoryProvider = Provider((ref) {
  final auth = ref.watch(authRepositoryProvider);
  return MockExamRepository(auth.client, auth.publicClient);
});
// These dependencies dispose cached results and drafts on user/preparation changes.
final mockScopeProvider = Provider(
  (ref) => (
    ref.watch(authControllerProvider.select((s) => s.user?.id)),
    ref.watch(preparationControllerProvider.select((s) => s.active?.id)),
  ),
);
final mockDetailProvider = FutureProvider.autoDispose.family<MockExam, String>((
  ref,
  id,
) {
  ref.watch(mockScopeProvider);
  return ref.watch(mockRepositoryProvider).detail(id);
}, retry: (_, _) => null);

class MockHistoryState {
  const MockHistoryState({
    this.items = const [],
    this.page = 0,
    this.totalPages = 1,
    this.loading = false,
    this.issue,
  });
  final List<MockExam> items;
  final int page, totalPages;
  final bool loading;
  final MockIssue? issue;
}

final mockHistoryProvider =
    NotifierProvider.autoDispose<MockHistoryController, MockHistoryState>(
      MockHistoryController.new,
    );

class MockHistoryController extends Notifier<MockHistoryState> {
  int _epoch = 0;
  @override
  MockHistoryState build() {
    ref.watch(mockScopeProvider);
    final epoch = ++_epoch;
    Future.microtask(() {
      if (ref.mounted && epoch == _epoch) load();
    });
    return const MockHistoryState(loading: true);
  }

  Future<void> load({bool more = false}) async {
    if (more && (state.loading || state.page >= state.totalPages)) return;
    final before = state;
    final epoch = ++_epoch;
    state = MockHistoryState(
      items: more ? before.items : [],
      page: more ? before.page : 0,
      totalPages: before.totalPages,
      loading: true,
    );
    try {
      final result = await ref
          .read(mockRepositoryProvider)
          .list(more ? before.page + 1 : 1);
      if (!ref.mounted || epoch != _epoch) return;
      state = MockHistoryState(
        items: [if (more) ...before.items, ...result.items],
        page: result.page,
        totalPages: result.totalPages,
      );
    } catch (error) {
      if (ref.mounted && epoch == _epoch) {
        state = MockHistoryState(
          items: more ? before.items : [],
          page: more ? before.page : 0,
          totalPages: before.totalPages,
          issue: mockIssue(error),
        );
      }
    }
  }
}

class MockMutationState {
  const MockMutationState({this.busy = false, this.issue});
  final bool busy;
  final MockIssue? issue;
}

final mockMutationProvider =
    NotifierProvider.autoDispose<MockMutationController, MockMutationState>(
      MockMutationController.new,
    );

class MockMutationController extends Notifier<MockMutationState> {
  int _epoch = 0;
  @override
  MockMutationState build() {
    ref.watch(mockScopeProvider);
    ++_epoch;
    return const MockMutationState();
  }

  Future<MockExam?> save(MockDraft draft) async {
    if (state.busy) return null;
    final epoch = ++_epoch;
    state = const MockMutationState(busy: true);
    try {
      final result = await ref.read(mockRepositoryProvider).save(draft);
      if (!ref.mounted || epoch != _epoch) return null;
      ref.invalidate(preparationHistoryProvider);
      ref.invalidate(mockHistoryProvider);
      ref.invalidate(dashboardProvider);
      ref.invalidate(statisticsProvider);
      ref.invalidate(mockDetailProvider(result.id));
      state = const MockMutationState();
      return result;
    } catch (error) {
      if (ref.mounted && epoch == _epoch) {
        state = MockMutationState(issue: mockIssue(error));
      }
      return null;
    }
  }

  Future<bool> delete(String id) async {
    if (state.busy) return false;
    final epoch = ++_epoch;
    state = const MockMutationState(busy: true);
    try {
      await ref.read(mockRepositoryProvider).delete(id);
      if (!ref.mounted || epoch != _epoch) return false;
      ref.invalidate(preparationHistoryProvider);
      ref.invalidate(mockHistoryProvider);
      ref.invalidate(dashboardProvider);
      ref.invalidate(statisticsProvider);
      ref.invalidate(mockDetailProvider(id));
      state = const MockMutationState();
      return true;
    } catch (error) {
      if (ref.mounted && epoch == _epoch) {
        state = MockMutationState(issue: mockIssue(error));
      }
      return false;
    }
  }
}

final profileSectionsProvider = FutureProvider.autoDispose
    .family<List<MockSection>, String>(
      (ref, id) => ref.watch(mockRepositoryProvider).sections(id),
      retry: (_, _) => null,
    );
final preparationDetailProvider = FutureProvider.autoDispose
    .family<Preparation, String>((ref, id) {
      final auth = ref.watch(
        authControllerProvider.select((s) => (s.status, s.user?.id)),
      );
      if (auth.$1 != AuthStatus.authenticated) {
        throw StateError('Authentication required');
      }
      return ref.watch(preparationRepositoryProvider).detail(id);
    }, retry: (_, _) => null);
final pinnedDraftProvider = FutureProvider.autoDispose
    .family<MockDraft, (String?, String)>((ref, key) async {
      final auth = ref.watch(
        authControllerProvider.select((s) => (s.status, s.user?.id)),
      );
      if (auth.$1 != AuthStatus.authenticated) {
        throw StateError('Authentication required');
      }
      final repository = ref.watch(mockRepositoryProvider);
      if (key.$1 != null) {
        final mock = await repository.detail(key.$1!);
        if (mock.preparationId != null) {
          final owner = await ref
              .read(preparationRepositoryProvider)
              .detail(mock.preparationId!);
          if (owner.isArchived) {
            throw StateError('Archived preparation');
          }
        }
        return MockDraft.edit(mock);
      }
      final prep = await ref
          .watch(preparationRepositoryProvider)
          .detail(key.$2);
      if (!prep.canCreateMock || prep.isArchived) {
        throw StateError('Preparation unavailable');
      }
      final sections = await repository.sections(prep.exam.id);
      final selected =
          sections
              .where(
                (s) =>
                    prep.profileId == null ||
                    prep.selectedSectionIds.contains(s.id),
              )
              .toList();
      if (prep.profileId != null &&
          selected.length != prep.selectedSectionIds.length) {
        throw StateError('Incomplete configuration');
      }
      return MockDraft(
        CalendarDate.local(ref.read(localNowProvider)()),
        preparationId: prep.id,
        answers: selected.map(MockAnswer.new).toList(),
      );
    }, retry: (_, _) => null);
final preparationHistoryProvider = FutureProvider.autoDispose
    .family<MockPage, (String, int)>((ref, key) {
      final auth = ref.watch(
        authControllerProvider.select((s) => (s.status, s.user?.id)),
      );
      if (auth.$1 != AuthStatus.authenticated) {
        throw StateError('Authentication required');
      }
      return ref.watch(mockRepositoryProvider).listPreparation(key.$1, key.$2);
    }, retry: (_, _) => null);
