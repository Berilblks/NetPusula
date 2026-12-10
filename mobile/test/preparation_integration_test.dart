import 'dart:async';
import 'package:dio/dio.dart' show ResponseBody;
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:netpusula/app/app.dart';
import 'package:netpusula/core/routing/app_router.dart';
import 'package:netpusula/features/auth/application/auth_controller.dart';
import 'package:netpusula/features/preparation/application/preparation_controller.dart';
import 'package:netpusula/features/preparation/domain/preparation.dart';
import 'package:netpusula/features/mock_exams/application/mock_exam_controller.dart';
import 'package:netpusula/features/dashboard/application/dashboard_provider.dart';
import 'package:netpusula/features/statistics/application/statistics_provider.dart';
import 'support/auth_fakes.dart';
import 'widget_test.dart' show tapVisible;
import 'statistics_test.dart' show statsPayload;

const codes = [
  'ALES',
  'KPSS_LISANS',
  'KPSS_ONLISANS',
  'KPSS_ORTAOGRETIM',
  'TYT',
  'AYT',
  'YDT',
  'DGS',
  'MSU',
  'YDS',
];
bool profiled(String code) =>
    ['TYT', 'AYT', 'YDT', 'MSU', 'YDS'].contains(code);
bool alternative(String code) => ['TYT', 'MSU'].contains(code);
Map<String, dynamic> catalog(String code) => {
  'id': code,
  'code': code,
  'name': code,
  'categoryCode': code.startsWith('KPSS') ? 'KPSS' : code,
  'requiresProfile': profiled(code),
  'isSelectable': true,
  'catalogVersion': 2,
  'maximumTargetNet': profiled(code) ? null : 100,
};
List<Map<String, dynamic>> profiles(String code) => [
  for (final label
      in (code == 'AYT'
          ? ['Sayısal', 'Eşit Ağırlık', 'Sözel']
          : ['YDS', 'YDT'].contains(code)
          ? ['Almanca', 'İngilizce']
          : ['Genel']))
    {
      'id': '$code.$label',
      'code': label,
      'name': label,
      'languageCode': ['YDS', 'YDT'].contains(code) ? label : null,
      'questionCapacity': 80,
      'catalogVersion': 2,
      'sections': [
        {
          'examSectionId': '$code.main',
          'questionCount': alternative(code) ? 75 : 80,
          'alternativeGroupCode': null,
        },
        if (alternative(code)) ...[
          {
            'examSectionId': '$code.din',
            'questionCount': 5,
            'alternativeGroupCode': 'RELIGION',
          },
          {
            'examSectionId': '$code.alt',
            'questionCount': 5,
            'alternativeGroupCode': 'RELIGION',
          },
        ],
      ],
    },
];
List<Map<String, dynamic>> sections(String code) => [
  for (final id in [
    'main',
    if (alternative(code)) ...['din', 'alt'],
  ])
    {
      'id': '$code.$id',
      'code': id,
      'name':
          id == 'din'
              ? 'Din Kültürü'
              : id == 'alt'
              ? 'Alternatif Felsefe'
              : 'Ana bölüm',
      'questionCount': id == 'main' ? (alternative(code) ? 75 : 80) : 5,
      'scoringMode': code == 'YDS' ? 'CorrectOnly' : 'Penalized',
      'penaltyDivisor': code == 'YDS' ? null : 4,
    },
];

class IntegrationHarness {
  IntegrationHarness() {
    h = Harness(
      dashboardReply: (_) {
        if (dashboardGate != null) {
          final gate = dashboardGate!;
          dashboardGate = null;
          return gate.future;
        }
        return jsonReply(
          dashboardPayload(target: selected == 'b' ? '42' : '60'),
        );
      },
      publicReply: (o) {
        if (o.path == '/api/exams') {
          return jsonReply(codes.map(catalog).toList());
        }
        final code = o.path.split('/')[3];
        return jsonReply(
          o.path.endsWith('/profiles') ? profiles(code) : sections(code),
        );
      },
      protectedReply: (o) async {
        if (o.path == '/api/statistics') {
          if (statisticsGate != null) {
            final gate = statisticsGate!;
            statisticsGate = null;
            return gate.future;
          }
          return jsonReply(statsPayload(count: selected == 'b' ? 1 : 2));
        }
        if (o.path == '/api/auth/me') return jsonReply(testUser);
        if (o.path == '/api/auth/logout') return jsonReply(null, 204);
        if (o.path == '/api/user-exams/active') {
          return selected == null
              ? jsonReply(null, 204)
              : jsonReply(rows[selected]);
        }
        if (o.path == '/api/user-exams' && o.method == 'GET') {
          return jsonReply(rows.values.toList());
        }
        if (o.path == '/api/user-exams' && o.method == 'POST') {
          lastCreate = Map<String, dynamic>.from(o.data as Map);
          final code = lastCreate!['examId'] as String;
          final id = 'p${rows.length}';
          for (final row in rows.values) {
            row['isSelected'] = false;
          }
          final profileId = lastCreate!['examProfileId'] as String?;
          rows[id] = {
            'id': id,
            'exam': {
              ...catalog(code),
              'maximumTargetNet': profileId == null ? 100 : 80,
            },
            'targetNet': lastCreate!['targetNet'],
            'examDate': lastCreate!['examDate'],
            'examProfileId': profileId,
            'selectedSectionIds': [
              '$code.main',
              ...((lastCreate!['alternativeSectionIds'] as List?) ?? []),
            ],
            'isSelected': true,
            'isArchived': false,
            'canCreateMock': true,
          };
          selected = id;
          return jsonReply(rows[id], 201);
        }
        if (o.path.startsWith('/api/user-exams/')) {
          final parts = o.path.split('/'), id = parts[3];
          if (o.method == 'GET') return jsonReply(rows[id]);
          if (o.method == 'PUT') {
            rows[id]!.addAll(Map<String, dynamic>.from(o.data as Map));
            return jsonReply(rows[id]);
          }
          final action = parts.last;
          if (action == 'select') {
            for (final row in rows.values) {
              row['isSelected'] = false;
            }
            rows[id]!['isSelected'] = true;
            selected = id;
          }
          if (action == 'archive') {
            rows[id]!['isArchived'] = true;
            rows[id]!['canCreateMock'] = false;
            rows[id]!['isSelected'] = false;
            if (selected == id) selected = null;
          }
          if (action == 'restore') {
            rows[id]!['isArchived'] = false;
            rows[id]!['canCreateMock'] = true;
          }
          return jsonReply(rows[id]);
        }
        if (o.path == '/api/mock-exams' && o.method == 'POST') {
          lastMock = Map<String, dynamic>.from(o.data as Map);
          return jsonReply({
            'id': 'mock',
            'preparationId': lastMock!['preparationId'],
            'name': lastMock!['name'],
            'takenAt': lastMock!['takenAt'],
            'totalNet': '10',
            'results': [],
          }, 201);
        }
        if (o.path == '/api/mock-exams') {
          return jsonReply({'items': [], 'page': 1, 'totalPages': 0});
        }
        return jsonReply({}, 404);
      },
    );
    h.storage.value = session();
  }
  Completer<ResponseBody>? dashboardGate, statisticsGate;
  late final Harness h;
  final rows = <String, Map<String, dynamic>>{};
  String? selected;
  Map<String, dynamic>? lastCreate, lastMock;
  void add(
    String id,
    String code, {
    bool archived = false,
    bool legacy = false,
  }) {
    rows[id] = {
      'id': id,
      'exam': catalog(code),
      'targetNet': 60,
      'examDate': '2027-01-01',
      'isSelected': selected == null && !archived,
      'isArchived': archived,
      'canCreateMock': !legacy && !archived,
      'transitionState': legacy ? 'SubtypeSelectionRequired' : null,
      'selectedSectionIds': <String>[],
    };
    if (selected == null && !archived) selected = id;
  }
}

Future<ProviderContainer> mountIntegration(
  WidgetTester t,
  IntegrationHarness h,
) async {
  final c = ProviderContainer(
    overrides: [
      authRepositoryProvider.overrideWithValue(h.h.repository),
      localNowProvider.overrideWithValue(() => DateTime(2026, 9, 30)),
    ],
  );
  addTearDown(c.dispose);
  addTearDown(h.h.dispose);
  await t.pumpWidget(
    UncontrolledProviderScope(container: c, child: const NetPusulaApp()),
  );
  await t.pumpAndSettle();
  return c;
}

Future<T> flush<T>(WidgetTester t, Future<T> future) async {
  final captured = future.then((value) => value);
  await t.pumpAndSettle();
  return captured;
}

void main() {
  for (final code in codes) {
    testWidgets(
      '$code selection, profile capacity, exact sections and preparationId',
      (t) async {
        final h = IntegrationHarness();
        final container = await mountIntegration(t, h);
        await tapVisible(t, find.byKey(const Key('goal.next')));
        await tapVisible(t, find.byKey(Key('exam.$code')));
        if (profiled(code)) {
          expect(
            t
                .widget<FilledButton>(find.byKey(const Key('goal.next')))
                .onPressed,
            isNull,
          );
          final p = profiles(code).last;
          await tapVisible(t, find.byKey(Key('profile.${p['id']}')));
          if (alternative(code)) {
            expect(
              t
                  .widget<FilledButton>(find.byKey(const Key('goal.next')))
                  .onPressed,
              isNull,
            );
            await tapVisible(t, find.byKey(Key('alternative.$code.alt')));
          }
        }
        await tapVisible(t, find.byKey(const Key('goal.next')));
        await t.enterText(find.byKey(const Key('goal.target')), '999');
        await tapVisible(t, find.byKey(const Key('goal.next')));
        expect(find.byKey(const Key('goal.target')), findsOneWidget);
        await t.enterText(find.byKey(const Key('goal.target')), '60,25');
        await tapVisible(t, find.byKey(const Key('goal.next')));
        await tapVisible(t, find.byKey(const Key('goal.date')));
        final ok =
            MaterialLocalizations.of(
              t.element(find.byType(DatePickerDialog)),
            ).okButtonLabel;
        await tapVisible(t, find.text(ok));
        await tapVisible(t, find.byKey(const Key('goal.next')));
        await tapVisible(t, find.byKey(const Key('goal.save')));
        expect(h.rows.length, 1);
        expect(h.lastCreate!['examId'], code);
        expect(h.lastCreate!['targetNet'], 60.25);
        expect(
          h.lastCreate!['examProfileId'],
          profiled(code) ? profiles(code).last['id'] : null,
        );
        container.read(appRouterProvider).push('/mock-exams/new');
        await t.pumpAndSettle();
        await t.enterText(find.byKey(const Key('mock.name')), 'Deneme');
        await tapVisible(t, find.byKey(const Key('mock.next')));
        expect(find.byKey(Key('correct.$code.main')), findsOneWidget);
        expect(find.byKey(Key('correct.$code.din')), findsNothing);
        if (alternative(code)) {
          expect(find.byKey(Key('correct.$code.alt')), findsOneWidget);
        }
        final draft = await container.read(
          pinnedDraftProvider((null, 'p0')).future,
        );
        expect(draft.preparationId, 'p0');
        expect(draft.answers.length, alternative(code) ? 2 : 1);
        draft.answers.first.correct = '10';
        draft.answers.first.wrong = '4';
        expect(
          draft.answers.first.blank,
          draft.answers.first.section.questions - 14,
        );
        expect(
          draft.answers.first.section.scoringMode,
          code == 'YDS' ? 'CorrectOnly' : 'Penalized',
        );
        final saved = await flush(
          t,
          container.read(mockMutationProvider.notifier).save(draft),
        );
        expect(saved!.totalNet, '10');
        expect(h.lastMock!['preparationId'], 'p0');
        expect(h.lastMock!.containsKey('totalNet'), false);
      },
    );
  }
  test(
    'profile choices reject missing, foreign and duplicate-group selection',
    () {
      final p = ExamProfile.fromJson(profiles('TYT').single);
      expect(p.validChoices({}), false);
      expect(p.validChoices({'RELIGION': 'TYT.alt'}), true);
      expect(p.validChoices({'RELIGION': 'MSU.alt'}), false);
      expect(
        p.validChoices({'RELIGION': 'TYT.alt', 'extra': 'TYT.din'}),
        false,
      );
      expect(NetTarget.fromJson('80.125').turkish, '80,125');
    },
  );
  testWidgets(
    'archive, restore, select and restart use server selection; historical access survives',
    (t) async {
      final h =
          IntegrationHarness()
            ..add('a', 'TYT')
            ..add('b', 'AYT');
      final c = await mountIntegration(t, h);
      c.read(appRouterProvider).push('/preparations');
      await t.pumpAndSettle();
      expect(find.text('TYT'), findsOneWidget);
      expect(find.text('AYT'), findsOneWidget);
      final controller = c.read(preparationControllerProvider.notifier);
      expect(await flush(t, controller.changeState('b', 'select')), true);
      await t.pumpAndSettle();
      expect(c.read(preparationControllerProvider).active!.id, 'b');
      expect(await flush(t, controller.changeState('b', 'archive')), true);
      await t.pumpAndSettle();
      expect(
        c.read(preparationControllerProvider).status,
        PreparationStatus.none,
      );
      expect(h.rows.length, 2);
      expect(await flush(t, controller.changeState('b', 'restore')), true);
      await t.pumpAndSettle();
      expect(c.read(preparationControllerProvider).active, isNull);
      expect(await flush(t, controller.changeState('a', 'select')), true);
      await t.pumpAndSettle();
      c.invalidate(preparationControllerProvider);
      await t.pumpAndSettle();
      expect(c.read(preparationControllerProvider).active!.id, 'a');
      final history = await flush(
        t,
        c.read(preparationHistoryProvider(('b', 1)).future),
      );
      expect(history.items, isEmpty);
    },
  );
  testWidgets(
    'legacy preparation preserves history and offers explicit new type without mock input',
    (t) async {
      final h = IntegrationHarness()..add('old', 'KPSS', legacy: true);
      final c = await mountIntegration(t, h);
      c.read(appRouterProvider).push('/preparations');
      await t.pumpAndSettle();
      expect(find.text('Yeni sınav türünü seç'), findsOneWidget);
      expect(find.text('Deneme geçmişi'), findsOneWidget);
      final failure = expectLater(
        c.read(pinnedDraftProvider((null, 'old')).future),
        throwsStateError,
      );
      await t.pumpAndSettle();
      await failure;
      expect(h.rows['old']!['exam']['code'], 'KPSS');
    },
  );
  testWidgets(
    'pinned draft cannot drift when another preparation is selected',
    (t) async {
      final h =
          IntegrationHarness()
            ..add('a', 'ALES')
            ..add('b', 'DGS');
      final c = await mountIntegration(t, h);
      final sub = c.listen(pinnedDraftProvider((null, 'a')), (_, __) {});
      addTearDown(sub.close);
      final draft = await flush(
        t,
        c.read(pinnedDraftProvider((null, 'a')).future),
      );
      await flush(
        t,
        c
            .read(preparationControllerProvider.notifier)
            .changeState('b', 'select'),
      );
      await t.pumpAndSettle();
      expect(
        identical(
          draft,
          await flush(t, c.read(pinnedDraftProvider((null, 'a')).future)),
        ),
        true,
      );
      draft.name = 'Pinned';
      await flush(t, c.read(mockMutationProvider.notifier).save(draft));
      expect(h.lastMock!['preparationId'], 'a');
      expect(c.read(preparationControllerProvider).active!.id, 'b');
    },
  );
  testWidgets(
    'late analytics from old preparation cannot replace new context; logout clears owned families',
    (t) async {
      final h =
          IntegrationHarness()
            ..add('a', 'ALES')
            ..add('b', 'DGS');
      final c = await mountIntegration(t, h);
      final statsSub = c.listen(statisticsProvider('all'), (_, __) {});
      addTearDown(statsSub.close);
      final listSub = c.listen(preparationsProvider, (_, __) {});
      addTearDown(listSub.close);
      await t.pumpAndSettle();
      final oldDashboard = Completer<ResponseBody>(),
          oldStatistics = Completer<ResponseBody>();
      h.dashboardGate = oldDashboard;
      h.statisticsGate = oldStatistics;
      c.invalidate(dashboardProvider);
      c.invalidate(statisticsProvider('all'));
      await t.pump();
      await t.pump();
      final change = c
          .read(preparationControllerProvider.notifier)
          .changeState('b', 'select');
      await t.pumpAndSettle();
      expect(await change, true);
      expect(c.read(dashboardProvider).asData!.value.target.value, '42');
      expect(c.read(statisticsProvider('all')).asData!.value.metrics.count, 1);
      oldDashboard.complete(jsonReply(dashboardPayload(target: '999')));
      oldStatistics.complete(jsonReply(statsPayload(count: 9)));
      await t.pumpAndSettle();
      expect(c.read(dashboardProvider).asData!.value.target.value, '42');
      expect(c.read(statisticsProvider('all')).asData!.value.metrics.count, 1);
      final logout = c.read(authControllerProvider.notifier).logout();
      await t.pumpAndSettle();
      await logout;
      expect(c.read(preparationsProvider).asData!.value, isEmpty);
      expect(c.read(preparationControllerProvider).active, isNull);
      expect(c.read(statisticsProvider('all')).hasError, true);
    },
  );
}
