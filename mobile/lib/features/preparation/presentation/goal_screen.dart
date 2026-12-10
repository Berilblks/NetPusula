import '../../mock_exams/application/mock_exam_controller.dart';
import '../../auth/presentation/premium_auth_page.dart';
import '../../../core/widgets/app_components.dart';
import '../../../core/theme/design_tokens.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';
import '../../../l10n/app_localizations.dart';
import '../../auth/application/auth_controller.dart';
import '../../auth/presentation/auth_widgets.dart';
import '../application/preparation_controller.dart';
import '../domain/preparation.dart';
import '../data/preparation_repository.dart';
import 'preparation_text.dart';

class GoalScreen extends ConsumerStatefulWidget {
  const GoalScreen({super.key, this.edit = false, this.preparation});
  final bool edit;
  final Preparation? preparation;
  @override
  ConsumerState<GoalScreen> createState() => _GoalScreenState();
}

class _GoalScreenState extends ConsumerState<GoalScreen> {
  int step = 0;
  PreparationExam? selected;
  ExamProfile? profile;
  final alternatives = <String, String>{};
  NetTarget? get maximum => profile?.maximum ?? selected?.maximum;
  CalendarDate? date;
  String? editingId;
  String? localError;
  final target = TextEditingController();
  final form = GlobalKey<FormState>();
  @override
  void initState() {
    super.initState();
    if (widget.edit) {
      final active =
          widget.preparation ?? ref.read(preparationControllerProvider).active;
      selected = active?.exam;
      date = active?.date;
      editingId = active?.id;
      target.text = active?.target.turkish ?? '';
    }
  }

  @override
  void dispose() {
    target.dispose();
    super.dispose();
  }

  CalendarDate get today => CalendarDate.local(ref.read(localNowProvider)());
  String? validateTarget(String? value) {
    final l = AppLocalizations.of(context)!;
    final net = NetTarget.parse(value ?? '');
    if (net == null) return l.prepTargetInvalid;
    final max = maximum;
    return max != null && net.units > max.units
        ? l.prepMaximum(max.turkish)
        : null;
  }

  Future<void> chooseDate() async {
    final minimum = today;
    final picked = await showDatePicker(
      context: context,
      initialDate:
          date == null || date!.compareTo(minimum) < 0
              ? minimum.pickerDate
              : date!.pickerDate,
      firstDate: minimum.pickerDate,
      lastDate: DateTime(9999, 12, 31),
    );
    if (picked != null && mounted) {
      setState(() {
        date = CalendarDate.local(picked);
        localError = null;
      });
    }
  }

  Future<void> submit() async {
    if (ref.read(preparationControllerProvider).saving || selected == null) {
      return;
    }
    final l = AppLocalizations.of(context)!;
    final error =
        validateTarget(target.text) ??
        (date == null || date!.compareTo(today) < 0 ? l.prepDateInvalid : null);
    if (error != null) {
      setState(() => localError = error);
      return;
    }
    FocusScope.of(context).unfocus();
    final success = await ref
        .read(preparationControllerProvider.notifier)
        .save(
          id: widget.edit ? editingId : null,
          profileId: profile?.id,
          alternativeSectionIds: alternatives.values.toList(),
          exam: selected!,
          target: NetTarget.parse(target.text)!,
          date: date!,
        );
    if (success && mounted) context.go('/home');
  }

  void next() {
    if (step == 2 && !form.currentState!.validate()) return;
    FocusScope.of(context).unfocus();
    setState(() {
      step++;
      localError = null;
    });
  }

  void back() {
    if (step > 0) {
      setState(() {
        step--;
        localError = null;
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final l = AppLocalizations.of(context)!;
    final state = ref.watch(preparationControllerProvider);
    final titles = [
      l.prepWelcome,
      l.prepExamTitle,
      l.prepTargetTitle,
      l.prepDateTitle,
      l.prepReviewTitle,
    ];
    final canContinue =
        step == 1
            ? selected != null &&
                (!selected!.requiresProfile ||
                    (profile != null && profile!.validChoices(alternatives)))
            : step == 3
            ? date != null && date!.compareTo(today) >= 0
            : true;
    return PopScope(
      canPop: widget.edit && !state.saving,
      onPopInvokedWithResult: (didPop, _) {
        if (!didPop && !state.saving && !widget.edit) back();
      },
      child: page(
        title: widget.edit ? l.editGoalAction : titles[step],
        subtitle:
            widget.edit
                ? selected?.code ?? ''
                : step == 0
                ? l.prepWelcomeBody
                : l.prepJourney,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            if (!widget.edit) ...[
              StepProgress(
                label: l.prepStep(step + 1),
                step: step + 1,
                total: 5,
              ),
            ],
            if (widget.edit) ...[
              targetField(l, state.saving),
              const SizedBox(height: AppSpace.xl),
              dateField(l, state.saving),
            ] else ...[
              if (step == 1) ...[
                examList(l),
                if (selected?.requiresProfile == true) profilePicker(),
              ],
              if (step == 2) targetField(l, state.saving),
              if (step == 3) dateField(l, state.saving),
              if (step == 4) ...[
                reviewRow(l.examLabel, '${selected!.code} · ${selected!.name}'),
                if (profile != null) reviewRow('Alan / dil', profile!.name),
                reviewRow(
                  l.targetLabel,
                  l.netValue(NetTarget.parse(target.text)!.turkish),
                ),
                reviewRow(
                  l.examDateLabel,
                  DateFormat.yMMMMd('tr').format(date!.pickerDate),
                ),
              ],
            ],
            if (localError != null) AuthNotice(localError!),
            if (state.issue != null)
              AuthNotice(preparationIssueText(l, state.issue!)),
            const SizedBox(height: AppSpace.xl),
            if (widget.edit || step == 4)
              AuthSubmit(
                key: const Key('goal.save'),
                label: widget.edit ? l.saveGoalAction : l.createGoalAction,
                busy: state.saving,
                onPressed: submit,
              )
            else
              FilledButton(
                key: const Key('goal.next'),
                onPressed: canContinue && !state.saving ? next : null,
                child: Text(l.continueAction),
              ),
            if (!widget.edit && step > 0)
              TextButton(
                key: const Key('goal.back'),
                onPressed: state.saving ? null : back,
                child: Text(l.backAction),
              ),
            const SizedBox(height: AppSpace.md),
            if (step == 0 || widget.edit)
              TextButton(
                onPressed:
                    state.saving ? null : () => context.go('/preparations'),
                child: const Text('Hazırlıklarım'),
              ),
            TextButton(
              onPressed:
                  state.saving
                      ? null
                      : () =>
                          ref.read(authControllerProvider.notifier).logout(),
              child: Text(l.logoutAction),
            ),
          ],
        ),
      ),
    );
  }

  Widget page({
    required String title,
    required String subtitle,
    required Widget child,
  }) =>
      widget.edit
          ? AuthPage(title: title, subtitle: subtitle, child: child)
          : PremiumAuthPage(
            title: title,
            subtitle: subtitle,
            onboarding: true,
            child: child,
          );

  Widget targetField(AppLocalizations l, bool busy) => Form(
    key: form,
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(l.prepTargetHint),
        const SizedBox(height: AppSpace.lg),
        TextFormField(
          key: const Key('goal.target'),
          controller: target,
          enabled: !busy,
          keyboardType: const TextInputType.numberWithOptions(decimal: true),
          textInputAction: TextInputAction.done,
          inputFormatters: [
            TextInputFormatter.withFunction(
              (oldValue, newValue) =>
                  RegExp(r'^\d{0,8}([,.]\d{0,4})?$').hasMatch(newValue.text)
                      ? newValue
                      : oldValue,
            ),
          ],
          decoration: InputDecoration(
            labelText: l.targetNetLabel,
            suffixText: l.mockNet,
          ),
          validator: validateTarget,
          onFieldSubmitted: (_) {
            if (!widget.edit) next();
          },
        ),
        if (maximum != null)
          Padding(
            padding: const EdgeInsets.only(top: 12),
            child: Text(l.prepMaximum(maximum!.turkish)),
          ),
      ],
    ),
  );
  Widget dateField(AppLocalizations l, bool busy) => Column(
    crossAxisAlignment: CrossAxisAlignment.stretch,
    children: [
      Text(l.prepDateHint),
      const SizedBox(height: AppSpace.lg),
      OutlinedButton.icon(
        key: const Key('goal.date'),
        onPressed: busy ? null : chooseDate,
        icon: const Icon(Icons.calendar_today_outlined),
        label: Text(
          date == null
              ? l.chooseDateAction
              : DateFormat.yMMMMd('tr').format(date!.pickerDate),
        ),
      ),
    ],
  );
  Widget reviewRow(String label, String value) => Padding(
    padding: const EdgeInsets.symmetric(vertical: 12),
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(label, style: Theme.of(context).textTheme.labelLarge),
        const SizedBox(height: AppSpace.sm),
        Text(value, style: Theme.of(context).textTheme.titleLarge),
      ],
    ),
  );
  Widget profilePicker() {
    final profiles = ref.watch(examProfilesProvider(selected!.id));
    final sections = ref.watch(profileSectionsProvider(selected!.id));
    return profiles.when(
      loading: () => const AppLoading(),
      error:
          (e, _) => Column(
            children: [
              const Text('Profil bilgileri yüklenemedi.'),
              TextButton(
                onPressed:
                    () => ref.invalidate(examProfilesProvider(selected!.id)),
                child: const Text('Tekrar dene'),
              ),
            ],
          ),
      data:
          (items) => Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              const Text('Alan / dil profili'),
              RadioGroup<String>(
                groupValue: profile?.id,
                onChanged:
                    (id) => setState(() {
                      profile = items.firstWhere((p) => p.id == id);
                      alternatives.clear();
                    }),
                child: Column(
                  children:
                      items
                          .map(
                            (p) => RadioListTile<String>(
                              key: Key('profile.${p.id}'),
                              value: p.id,
                              title: Text(p.name),
                              subtitle: Text(
                                'En fazla ${p.maximum.turkish} net',
                              ),
                            ),
                          )
                          .toList(),
                ),
              ),
              if (profile != null)
                ...profile!.alternativeGroups.map(
                  (group) => sections.when(
                    loading: () => const AppLoading(),
                    error:
                        (e, _) => TextButton(
                          onPressed:
                              () => ref.invalidate(
                                profileSectionsProvider(selected!.id),
                              ),
                          child: const Text('Bölümleri yeniden yükle'),
                        ),
                    data:
                        (all) => RadioGroup<String>(
                          groupValue: alternatives[group],
                          onChanged:
                              (id) => setState(() => alternatives[group] = id!),
                          child: Column(
                            children: [
                              const Text(
                                'Cevaplayacağın seçenek (yalnız birini seç)',
                              ),
                              ...profile!.members
                                  .where((m) => m.alternativeGroup == group)
                                  .map(
                                    (m) => RadioListTile<String>(
                                      key: Key('alternative.${m.sectionId}'),
                                      value: m.sectionId,
                                      title: Text(
                                        all
                                            .firstWhere(
                                              (s) => s.id == m.sectionId,
                                            )
                                            .name,
                                      ),
                                    ),
                                  ),
                            ],
                          ),
                        ),
                  ),
                ),
            ],
          ),
    );
  }

  Widget examList(AppLocalizations l) {
    final catalogue = ref.watch(examCatalogueProvider);
    return catalogue.when(
      loading: () => const AppLoading(),
      error:
          (error, __) => Column(
            children: [
              AuthNotice(
                preparationIssue(error) == PreparationIssue.unexpected
                    ? l.prepLoadError
                    : preparationIssueText(l, preparationIssue(error)),
              ),
              TextButton(
                onPressed: () => ref.invalidate(examCatalogueProvider),
                child: Text(l.retryAction),
              ),
            ],
          ),
      data:
          (exams) =>
              exams.isEmpty
                  ? Column(
                    children: [
                      Text(l.examListEmpty),
                      TextButton(
                        onPressed: () => ref.invalidate(examCatalogueProvider),
                        child: Text(l.retryAction),
                      ),
                    ],
                  )
                  : RadioGroup<String>(
                    groupValue: selected?.id,
                    onChanged: (id) {
                      if (id == null) return;
                      final exam = exams.firstWhere((exam) => exam.id == id);
                      setState(() {
                        if (selected?.id != id) target.clear();
                        selected = exam;
                        profile = null;
                        alternatives.clear();
                      });
                    },
                    child: Column(
                      children:
                          exams
                              .map(
                                (exam) => Card(
                                  color:
                                      selected?.id == exam.id
                                          ? Theme.of(
                                            context,
                                          ).colorScheme.primaryContainer
                                          : null,
                                  child: RadioListTile<String>(
                                    key: Key('exam.${exam.id}'),
                                    value: exam.id,
                                    title: Text(exam.code),
                                    subtitle: Text(exam.name),
                                  ),
                                ),
                              )
                              .toList(),
                    ),
                  ),
    );
  }
}
