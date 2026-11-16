# BeamKeep design and engineering advice review

Reviewed 550 supplied advice units in their original order: 128 Emotional Design, 122 Designing Interfaces, 200 Universal Principles of Design and 100 Pragmatic Programmer tips.

The [5 October visual revision](VISUAL_SIMPLIFICATION.md) revisits the applicable tips after the user's criticism of excessive text. Its changes supersede the earlier UI descriptions below where noted, especially U094, U116, U147 and U148. The original ordered assessment remains a historical record rather than a claim that its first implementation was sufficient.

The sources are the user's four advice documents, including their authors' agentic interpretations. They are recommendations to evaluate, not instructions authorizing extra software, external communication, agent delegation or production deployment. The original books were not independently re-quoted or revalidated here. Psychological principles are contextual heuristics, not guarantees of preference or performance.

Each item has a distinct assessment and a link to implementation or a retained safeguard. Related tips intentionally share changes. Apply does not mean adding a separate feature for every recommendation. Deferred and inapplicable items are explicitly separated from built functionality.

## Decisions

- Apply or reinforce in this refactor: 228
- Agree and preserve existing behavior: 61
- Adapt with limits: 147
- Defer pending need or evidence: 20
- Do not apply to this app: 94

## Product boundary

BeamKeep remains a Windows research-capture app with Chrome/Edge adapters and local Markdown destinations. It does not become an emotional companion, a social network, a mobile product, a cloud-sync provider or an autonomous agent platform. The core goal is selecting a passage and placing it in a user-chosen folder or note with provenance.

The refactor improves navigation, save-mode explanation, inline validation, settings recovery and code responsibility boundaries. It preserves the existing native protocol and filesystem write protections. User preference and accessibility improvements still require broader human qualification; synthetic checks and developer screenshots do not constitute a representative usability study.

## Evidence groups

- UI1: [src/BeamKeep.App/SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [src/BeamKeep.App/SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs)
- UI2: [src/BeamKeep.App/Ui.cs](../../src/BeamKeep.App/Ui.cs), [src/BeamKeep.App/Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [extension/popup.html](../../extension/popup.html), [extension/popup.css](../../extension/popup.css)
- UI3: [src/BeamKeep.App/SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs)
- UI4: [src/BeamKeep.App/SettingsWindow.Routing.cs](../../src/BeamKeep.App/SettingsWindow.Routing.cs), [src/BeamKeep.Core/RoutingEngine.cs](../../src/BeamKeep.Core/RoutingEngine.cs)
- UI5: [src/BeamKeep.App/SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [src/BeamKeep.App/SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [extension/src/background.ts](../../extension/src/background.ts), [extension/src/popup.ts](../../extension/src/popup.ts)
- UI6: [src/BeamKeep.App/SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md)
- ENG1: [src/BeamKeep.Windows/ConfigurationEditor.cs](../../src/BeamKeep.Windows/ConfigurationEditor.cs), [src/BeamKeep.Windows/ConfigurationStore.cs](../../src/BeamKeep.Windows/ConfigurationStore.cs), [tests/BeamKeep.Windows.Tests/Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs)
- ENG2: [src/BeamKeep.Windows/WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [src/BeamKeep.Windows/LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [src/BeamKeep.App/SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs)
- ENG3: [src/BeamKeep.Windows/SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [src/BeamKeep.Windows/NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [src/BeamKeep.Windows/OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [extension/src/background.ts](../../extension/src/background.ts)
- ENG4: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [tests/BeamKeep.Core.Tests/Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [tests/BeamKeep.Windows.Tests/Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs)

## Source order

[Emotional Design](#emotional-design) · [Designing Interfaces](#designing-interfaces) · [Universal Principles of Design](#universal-principles-of-design) · [The Pragmatic Programmer](#the-pragmatic-programmer)

## Emotional Design

### E001 Balance utility, beauty, and emotion

Supplied advice: Judge a product by usability, practicality, aesthetics, and emotional impact rather than by function alone.

Supplied agentic interpretation: Agentic development should use separate acceptance criteria for task success, visual quality, and emotional/user experience; passing tests alone is not enough.

**Assessment: Apply or reinforce in this refactor.** Visual quality is checked alongside successful capture and understandable feedback.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### E002 Design for context and mood

Supplied advice: The best design choice can change with occasion, context, and the user’s state.

Supplied agentic interpretation: Agents should avoid a single universal UI solution and select patterns using persona, environment, task urgency, device, and usage context.

**Assessment: Adapt with limits.** The context is quiet desktop research; the interface does not infer mood.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### E003 Design at three levels

Supplied advice: Consider visceral appearance, behavioral use, and reflective meaning together.

Supplied agentic interpretation: Use three independent review lenses: first-impression quality, task effectiveness, and long-term trust/meaning; one strong layer should not hide failure in another.

**Assessment: Apply or reinforce in this refactor.** The overview, task controls and truthful outcomes address appearance, use and trust.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### E004 Treat emotion as part of cognition

Supplied advice: Emotion influences perception, reasoning, behavior, and decision making.

Supplied agentic interpretation: Agentic evaluators should model emotional consequences as functional requirements, especially frustration, anxiety, confidence, delight, and trust.

**Assessment: Adapt with limits.** Reduce avoidable anxiety through clear outcomes without claiming to measure emotion.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### E005 Do not confuse usability with enjoyment

Supplied advice: A usable product can still be unpleasant, while an attractive product can be inefficient.

Supplied agentic interpretation: Agents should test usability and desirability separately; neither visual polish nor functional correctness should be accepted as a proxy for the other.

**Assessment: Adapt with limits.** Screenshot inspection and functional checks remain separate forms of evidence.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### E006 Design for personal meaning

Supplied advice: People value objects partly because of memories, stories, identity, and associations.

Supplied agentic interpretation: Agents should preserve continuity, history, user-created state, and meaningful personalization instead of treating all user data as disposable configuration.

**Assessment: Agree and preserve existing behavior.** Keep destination names, existing notes and saved configuration compatible.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### E007 Let positive emotion support problem solving

Supplied advice: Positive affect can broaden thought and make people more tolerant of minor difficulties.

Supplied agentic interpretation: Agents should prefer calm, reassuring feedback and graceful recovery over punitive error experiences, while still fixing the underlying usability defect.

**Assessment: Apply or reinforce in this refactor.** Errors explain recovery without blaming the researcher.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### E008 Give autonomous systems value-like priorities

Supplied advice: Norman argues that autonomous machines need mechanisms analogous to affect to turn intelligence into action.

Supplied agentic interpretation: For AI agents, implement explicit priorities, risk signals, confidence, resource state, and stopping criteria rather than relying on undirected reasoning alone.

**Assessment: Adapt with limits.** Explicit write and retry policies serve this utility better than simulated affect.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### E009 Use aesthetics as a usability aid

Supplied advice: Attractive designs can be perceived as easier to use and can improve the user’s problem-solving state.

Supplied agentic interpretation: Agents should treat visual design as part of performance, but verify with behavioral testing so attractiveness does not mask interaction problems.

**Assessment: Apply or reinforce in this refactor.** Use readable hierarchy and restrained styling; appearance cannot certify correctness.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### E010 Create positive affect when exploration is valuable

Supplied advice: Relaxed, positive states broaden attention and support creativity and alternative solutions.

Supplied agentic interpretation: Exploratory agent-generated interfaces should reduce intimidation, make experimentation reversible, and use encouraging feedback when users need to learn or create.

**Assessment: Apply or reinforce in this refactor.** Routing preview supports exploration without creating a note.

Implementation or retained safeguard: [SettingsWindow.Routing.cs](../../src/BeamKeep.App/SettingsWindow.Routing.cs), [RoutingEngine.cs](../../src/BeamKeep.Core/RoutingEngine.cs).

### E011 Use focused design for stressful tasks

Supplied advice: Anxiety narrows attention toward immediate details.

Supplied agentic interpretation: For high-stress or safety-critical software, agents should surface only essential information, keep state continuously visible, and eliminate ambiguous actions.

**Assessment: Apply or reinforce in this refactor.** Show the save result and its next action before background detail.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### E012 Avoid excessive anxiety and alarm

Supplied advice: Too much negative affect can create tunnel vision and cause obvious alternatives to be missed.

Supplied agentic interpretation: Agents should escalate alerts by severity and suppress redundant alarms; a wall of warnings is a safety failure, not extra caution.

**Assessment: Apply or reinforce in this refactor.** Move technical qualifications into help and contextual mode guidance.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### E013 Separate divergent and convergent work

Supplied advice: Creative generation benefits from a relaxed state; execution and checking require concentrated attention.

Supplied agentic interpretation: Multi-agent workflows should separate independent ideation agents from focused implementation and verification agents rather than forcing one cognitive mode throughout.

**Assessment: Adapt with limits.** Separate design decisions from verification; no agent orchestration is added.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### E014 Know which processing level you are designing for

Supplied advice: Visceral, behavioral, and reflective processing respond to different design properties.

Supplied agentic interpretation: Agents should declare the intended level for major decisions - appearance, interaction, or meaning - so evaluation criteria match the objective.

**Assessment: Apply or reinforce in this refactor.** Judge the overview by orientation and forms by predictable completion.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### E015 Design safe behavior for stress

Supplied advice: Under high anxiety, people fall back on simple, habitual actions.

Supplied agentic interpretation: Agents should make emergency actions conform to likely instinctive behavior and rehearse critical flows with simulations instead of depending on instructions read under pressure.

**Assessment: Agree and preserve existing behavior.** Uncertain saves remain conservative and never automatically retry.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### E016 Make safety actions physically and conceptually obvious

Supplied advice: Panic hardware works because the safe action matches what people naturally do under stress.

Supplied agentic interpretation: For software, destructive recovery, emergency stop, rollback, and escape controls should be obvious, reachable, and require minimal inference.

**Assessment: Apply or reinforce in this refactor.** Native pickers offer cancellation; removal explains that notes remain.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### E017 Rehearse rare critical scenarios

Supplied advice: Training is effective when emergency responses become familiar and are periodically tested.

Supplied agentic interpretation: Agentic systems should run recurring incident simulations, recovery drills, and chaos tests so failure handling is practiced rather than improvised.

**Assessment: Agree and preserve existing behavior.** Keep lock, malformed input, replay and promotion failure scenarios.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### E018 Respect predispositions without treating them as destiny

Supplied advice: Some visceral reactions are biologically prepared, but experience and culture can modify them.

Supplied agentic interpretation: Agents may use general human-factors heuristics as priors, but must validate against the actual audience rather than treating population tendencies as deterministic rules.

**Assessment: Adapt with limits.** Use conventional controls without claiming universal psychological responses.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### E019 Use sensory qualities deliberately

Supplied advice: Color, sound, shape, texture, and other sensory properties influence immediate affect.

Supplied agentic interpretation: Agents generating interfaces should include visual and auditory hierarchy in requirements and test accessibility, not leave sensory design as post-processing.

**Assessment: Apply or reinforce in this refactor.** Contrast, spacing and focus cues carry information; sound is unnecessary.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### E020 Make feedback compatible with the desired emotional state

Supplied advice: Normal operation can be pleasant; danger states should become unmistakably focused.

Supplied agentic interpretation: Adaptive UIs can shift tone, density, and alerting when risk changes, but the transition should be rule-based and independently testable.

**Assessment: Apply or reinforce in this refactor.** Problem text is explicit and visually distinct from quiet informational status.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### E021 Keep critical information available during anxiety

Supplied advice: When users are tense, they need required information and feedback immediately at hand.

Supplied agentic interpretation: Agents should avoid hiding essential state behind navigation, tooltips, or memory-dependent steps in high-consequence workflows.

**Assessment: Apply or reinforce in this refactor.** Keep settings outcomes in a persistent footer and form errors beside inputs.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### E022 Prevent design from demanding creativity during emergencies

Supplied advice: Extreme stress reduces flexible problem solving.

Supplied agentic interpretation: Autonomous development should convert emergency responses into predetermined, tested procedures with safe defaults and constrained choices.

**Assessment: Agree and preserve existing behavior.** Recovery instructions say inspect uncertain writes instead of improvising retries.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### E023 Map design properties to the three levels

Supplied advice: Appearance mainly serves visceral design; effective use serves behavioral design; self-image, memory, and meaning serve reflective design.

Supplied agentic interpretation: Agents should maintain separate design checklists for these three layers and trace each major UI decision to the layer it is intended to support.

**Assessment: Apply or reinforce in this refactor.** Connect first-use guidance, capture behavior and ownership of notes.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### E024 Do not optimize only one level

Supplied advice: Real experiences combine visceral, behavioral, and reflective responses.

Supplied agentic interpretation: Agentic optimization should be multi-objective; a visually impressive interface that harms task completion or trust should fail the gate.

**Assessment: Adapt with limits.** A polished screen still needs protocol and filesystem regression evidence.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### E025 Know the target audience

Supplied advice: No single design can satisfy everyone because people differ in experience, personality, culture, and preferences.

Supplied agentic interpretation: Agents should bind design decisions to explicit user groups and reject unspecified “the user” assumptions.

**Assessment: Apply or reinforce in this refactor.** Design for a researcher unfamiliar with browser extensions and save modes.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### E026 Treat reflective design as long-term design

Supplied advice: Reflective responses extend into memory, identity, pride, ownership, and future expectations.

Supplied agentic interpretation: Agents should evaluate retention of trust, explainability, history, ownership, and post-use memory, not only immediate task metrics.

**Assessment: Agree and preserve existing behavior.** Preserve local Markdown ownership and disclose what a receipt actually confirms.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### E027 Include service in the product experience

Supplied advice: Customer interaction and service contribute to reflective meaning.

Supplied agentic interpretation: Agentic development should treat support flows, escalation, recovery, and handoff to humans as part of the product, not external operations.

**Assessment: Apply or reinforce in this refactor.** Provide task-oriented setup and recovery within the app and illustrated guide.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### E028 Design for memories and associations

Supplied advice: Long-lasting attachment often comes from the history of interaction and the memories an object evokes.

Supplied agentic interpretation: Agents should preserve user history and continuity where beneficial, with privacy controls, and avoid redesigns that casually erase meaningful accumulated context.

**Assessment: Agree and preserve existing behavior.** The refactor retains existing notes and stored destination identities.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### E029 Do not dismiss sentimental value

Supplied advice: An object can be emotionally valuable even if critics consider it aesthetically weak or ordinary.

Supplied agentic interpretation: Agents should not rank only expert-design aesthetics; user attachment, familiarity, and personal meaning can legitimately outweigh stylistic purity.

**Assessment: Adapt with limits.** Keep familiar names and shortcuts rather than replacing them for stylistic purity.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### E030 Use multiple media when they enrich memory

Supplied advice: Sound and other contextual cues can strengthen recollection beyond a static visual record.

Supplied agentic interpretation: For memory-oriented software, agents should consider multimodal context when it adds real value, but make capture consented, inspectable, and privacy-preserving.

**Assessment: Defer pending need or evidence.** Audio and multimodal capture require a separate product need and permission model.

No corresponding product feature is claimed.

### E031 Recognize products as expressions of self

Supplied advice: People use products and styles to communicate identity to themselves and others.

Supplied agentic interpretation: Agents should consider identity signaling in customization, profiles, themes, and public outputs while avoiding manipulative status pressure.

**Assessment: Adapt with limits.** Meaningful destination names suffice; public profiles and status signaling do not.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### E032 Account for cultural variation in self-image

Supplied advice: Reflective meaning and status differ strongly across cultures and groups.

Supplied agentic interpretation: Agentic systems should localize more than language: symbolism, tone, defaults, and social visibility should be evaluated for cultural fit.

**Assessment: Defer pending need or evidence.** Localization requires audience evidence and translated copy, beyond this refactor.

No corresponding product feature is claimed.

### E033 Give products a coherent personality

Supplied advice: Appearance, behavior, language, positioning, and marketing should support the same intended personality.

Supplied agentic interpretation: Agents should enforce a shared voice-and-behavior specification across UI copy, error messages, animations, notifications, and autonomous-agent responses.

**Assessment: Apply or reinforce in this refactor.** Use one calm vocabulary and control system across Windows and the popup.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### E034 Prefer consistency over erratic charm

Supplied advice: An inconsistent personality makes behavior hard to predict and creates irritation.

Supplied agentic interpretation: Agentic software should maintain stable interaction contracts; creative variation must not make the system unpredictable about permissions, errors, or task behavior.

**Assessment: Apply or reinforce in this refactor.** Keep action labels and feedback semantics stable across screens.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### E035 Tend the personality of the brand and service

Supplied advice: The personality of the company and brand needs maintenance just as the artifact does.

Supplied agentic interpretation: Agents should review generated content and behavior against persistent brand principles rather than letting each model or session invent a new persona.

**Assessment: Adapt with limits.** Maintain product copy consistently without inventing brand marketing infrastructure.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### E036 Favor durable value over fashion for essential products

Supplied advice: Fundamental tools should prioritize long-lasting effectiveness over short-lived trends.

Supplied agentic interpretation: For infrastructure, productivity, and accessibility software, agents should prefer stable conventions and compatibility; trend-driven departures require measured user benefit.

**Assessment: Apply or reinforce in this refactor.** Retain native controls and platform conventions rather than a fashionable framework.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### E037 Treat first impressions as real design work

Supplied advice: Visceral design is dominated by immediate look, feel, and sound.

Supplied agentic interpretation: Agents should include first-use and screenshot-level review, but never let first-impression scoring override functional or accessibility failures.

**Assessment: Apply or reinforce in this refactor.** Inspect the running first-use overview instead of relying on source layout alone.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### E038 Use sensory details to reinforce quality

Supplied advice: Small material, visual, or auditory cues can strongly influence perceived quality.

Supplied agentic interpretation: Agentic UI systems should define reusable micro-interaction and feedback standards so details are intentional and consistent rather than randomly generated.

**Assessment: Apply or reinforce in this refactor.** Consistent margins, typography, button heights and focus cues improve detail quality.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### E039 Start behavioral design with function

Supplied advice: A product first has to perform the job people need done.

Supplied agentic interpretation: Agents should validate the user outcome before expanding features; feature count is not evidence of useful function.

**Assessment: Agree and preserve existing behavior.** Capturing a passage into real Markdown remains the core outcome.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### E040 Evaluate four behavioral dimensions

Supplied advice: Good behavioral design depends on function, understandability, usability, and physical or interaction feel.

Supplied agentic interpretation: Agentic reviews should score all four dimensions independently so “works technically” is not accepted as “works for people.”

**Assessment: Adapt with limits.** Check task completion and comprehension; user preference still needs real research.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### E041 Study real usage before adding features

Supplied advice: Designers often add features without observing the activities customers actually perform.

Supplied agentic interpretation: Agents should retrieve research, telemetry, support evidence, and contextual observations before proposing substantial feature work.

**Assessment: Adapt with limits.** Use the user's stated workflow and prior demonstrations, without inventing telemetry.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### E042 Design around activities and goals

Supplied advice: Real needs concern sequences of actions and outcomes, not isolated functions.

Supplied agentic interpretation: Agents should model end-to-end jobs, states, and transitions, then test complete workflows instead of optimizing screens independently.

**Assessment: Apply or reinforce in this refactor.** Organize around destination setup, website routing, browser capture and note reading.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### E043 Discover latent problems through observation

Supplied advice: Users often adapt to poor designs without recognizing the problem as a design issue.

Supplied agentic interpretation: Agents should search for workarounds, repeated errors, manual steps, and support tickets as signals of hidden design opportunities.

**Assessment: Adapt with limits.** The user's X/Y routing example exposes the need for a concrete preview.

Implementation or retained safeguard: [SettingsWindow.Routing.cs](../../src/BeamKeep.App/SettingsWindow.Routing.cs), [RoutingEngine.cs](../../src/BeamKeep.Core/RoutingEngine.cs).

### E044 Prevent predictable errors by construction

Supplied advice: A better design can make an incorrect action impossible or unlikely.

Supplied agentic interpretation: Agentic development should prefer constraints, safe types, disabled-invalid states, previews, and reversible operations over error messages after failure.

**Assessment: Apply or reinforce in this refactor.** Disable incomplete submissions and validate constrained fields before saving.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### E045 Provide a clear conceptual model

Supplied advice: People perform better when they can understand how a system works and predict outcomes.

Supplied agentic interpretation: Agents should make state, causality, permissions, and consequences inspectable, especially in autonomous features that otherwise appear mysterious.

**Assessment: Apply or reinforce in this refactor.** Explain selection, rules, default, chooser and local note as one causal flow.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### E046 Use informative feedback

Supplied advice: Feedback is essential to understanding and trust.

Supplied agentic interpretation: Every significant agent action should leave timely evidence of what happened, what changed, and what remains uncertain.

**Assessment: Apply or reinforce in this refactor.** Settings actions report what changed and file checks state their limits.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### E047 Prototype early and cheaply

Supplied advice: Rapid prototypes should be tested with prospective users before implementation hardens.

Supplied agentic interpretation: Agentic teams should generate disposable prototypes or sandboxes first, gather evidence, and only then commit to high-cost architecture or polished implementation.

**Assessment: Adapt with limits.** Use a runnable preview build; no disposable parallel UI is introduced.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### E048 Iterate behavioral design with users

Supplied advice: Human-centered testing and redesign are especially effective for usability and task performance.

Supplied agentic interpretation: Use an independent usability/test agent and representative user evidence; the implementing agent should not be the sole judge of its own interaction design.

**Assessment: Defer pending need or evidence.** Representative usability studies are still needed; screenshots are not user studies.

No corresponding product feature is claimed.

### E049 Do not bolt usability on at the end

Supplied advice: Behavioral quality has to be built into the design process from the beginning.

Supplied agentic interpretation: Agents should create UX acceptance criteria during planning and fail tasks that defer usability, accessibility, or recovery to “later polish.”

**Assessment: Apply or reinforce in this refactor.** Labels, focus, contrast and recovery are built into controls and forms.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### E050 Design for actual users, not the designer

Supplied advice: A “next bench” approach fails when designers and users have different expertise or context.

Supplied agentic interpretation: Agentic systems should explicitly compare builder assumptions against user personas, roles, domain expertise, and accessibility needs.

**Assessment: Apply or reinforce in this refactor.** Explain browser setup separately from choosing where notes go.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### E051 Use reflective design for meaning and identity

Supplied advice: Reflective design concerns message, culture, status, self-image, and personal satisfaction.

Supplied agentic interpretation: Agents should evaluate what a feature communicates about the user and product, not just whether the interaction is efficient.

**Assessment: Adapt with limits.** Support user-owned note organization without identity or social features.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### E052 Make unusual designs learnable

Supplied advice: A novel design can succeed when its underlying model becomes obvious after explanation.

Supplied agentic interpretation: Agents should permit novelty only when onboarding is brief and the learned interaction remains predictable thereafter.

**Assessment: Apply or reinforce in this refactor.** Explain the unfamiliar destination concept using ordinary folder and note examples.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### E053 Combine the three levels deliberately

Supplied advice: Strong products can satisfy visceral appeal, behavioral performance, and reflective meaning at once.

Supplied agentic interpretation: Multi-agent design reviews should look for conflicts and synergies across all three levels instead of optimizing them independently.

**Assessment: Apply or reinforce in this refactor.** Use a coherent workflow, readable appearance and conservative save feedback together.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### E054 Distinguish excitement from manipulation

Supplied advice: Fear and confusion can be intentionally created, but deceptive manipulation damages the relationship.

Supplied agentic interpretation: Agentic systems should flag designs that manufacture disorientation, urgency, or dependency without user benefit and route them to ethical review.

**Assessment: Do not apply to this app.** Manufactured urgency, confusion and dependency do not serve research capture.

No corresponding product feature is claimed.

### E055 Preserve a coherent creative vision

Supplied advice: Cohesive thematic design rarely emerges from uncontrolled compromise.

Supplied agentic interpretation: Use a clear design owner or synthesis agent to maintain coherence while keeping independent evaluators for usability, accessibility, safety, and evidence.

**Assessment: Apply or reinforce in this refactor.** A shared control system maintains one direction across the app.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### E056 Use committees where they help, not everywhere

Supplied advice: Consensus iteration is strong for behavioral usability but can flatten visceral and reflective character.

Supplied agentic interpretation: Agentic workflows should use broad review for correctness and usability, but independent creative proposals plus a decisive judge for identity and aesthetic direction.

**Assessment: Adapt with limits.** Review against concrete criteria rather than adding consensus or committee machinery.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### E057 Know whether you want broad appeal or distinctive vision

Supplied advice: Mass optimization and artistic distinctiveness are different objectives with different risk.

Supplied agentic interpretation: Before autonomous generation, encode the product strategy; otherwise agents may average away differentiation or chase novelty against business needs.

**Assessment: Adapt with limits.** Favor an understandable productivity tool over an artistic or mass-market experiment.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### E058 Test and revise successful products

Supplied advice: For products intended to serve many people, iterative testing remains a reliable route to fit.

Supplied agentic interpretation: Agents should require empirical feedback loops after release and update hypotheses from real use rather than treating a one-shot generated design as final.

**Assessment: Defer pending need or evidence.** Post-release usability feedback is valuable but no release study occurs here.

No corresponding product feature is claimed.

### E059 Design for richness, not only efficiency

Supplied advice: Technology should contribute enjoyment and richness as well as improved task performance.

Supplied agentic interpretation: Agents should consider delight, confidence, curiosity, and emotional tone as product outcomes when they do not interfere with the user’s primary goal.

**Assessment: Adapt with limits.** Calmness and readability add pleasure without entertainment features.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### E060 Present ambient information pleasantly

Supplied advice: Peripheral information can be useful when it informs without demanding attention.

Supplied agentic interpretation: Agents should use low-salience status indicators for background state and reserve interruptions for conditions that genuinely require action.

**Assessment: Apply or reinforce in this refactor.** Configuration counts and fallback state are quiet summaries, not interrupting alerts.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### E061 Learn from artists and entertainment

Supplied advice: Art, music, drama, and games contain mature techniques for emotion and engagement.

Supplied agentic interpretation: Agentic design research should include adjacent creative disciplines rather than learning only from software competitors.

**Assessment: Adapt with limits.** Use composition and rhythm sparingly; entertainment research is not a requirement.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### E062 Pursue beauty, fun, and utility together

Supplied advice: Pleasure and aesthetics need not be enemies of function.

Supplied agentic interpretation: Agents should search for solutions that satisfy usefulness and emotional quality simultaneously instead of treating delight as decorative scope.

**Assessment: Adapt with limits.** Improve visual quality while keeping note capture efficient and reliable.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### E063 Compress functionality without destroying clarity

Supplied advice: Multifunctionality and compactness are valuable only when the design remains usable and aesthetically coherent.

Supplied agentic interpretation: Agents should resist feature packing that raises cognitive load; component density should be justified by task frequency and evidence.

**Assessment: Apply or reinforce in this refactor.** Reveal technical detail on demand rather than pack every screen with warnings.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### E064 Use positive emotion to encourage exploration

Supplied advice: Joy and interest broaden thought and support learning and play.

Supplied agentic interpretation: Exploratory software should reward safe experimentation, make undo easy, and avoid shaming feedback that narrows users into defensive behavior.

**Assessment: Apply or reinforce in this refactor.** Settings undo and routing preview make experimentation safer.

Implementation or retained safeguard: [ConfigurationEditor.cs](../../src/BeamKeep.Windows/ConfigurationEditor.cs), [ConfigurationStore.cs](../../src/BeamKeep.Windows/ConfigurationStore.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### E065 Use playfulness consistently with the brand

Supplied advice: Playful details can reinforce a product identity when they fit the context.

Supplied agentic interpretation: Agents should gate humor, whimsy, and animation by brand and task seriousness; the same behavior is inappropriate in every domain.

**Assessment: Do not apply to this app.** Humor and whimsical animation could distract from a research passage.

No corresponding product feature is claimed.

### E066 Recognize multiple kinds of pleasure

Supplied advice: Pleasure can be physical, social, psychological, and ideological.

Supplied agentic interpretation: Agentic evaluation should ask which kind of pleasure a feature is meant to support and avoid conflating engagement with genuine user benefit.

**Assessment: Adapt with limits.** Support confidence and ownership; do not equate engagement with benefit.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### E067 Judge delight in context

Supplied advice: What is delightful depends heavily on the situation and audience.

Supplied agentic interpretation: Agents should avoid universal “fun” patterns and test emotional tone against task stakes, culture, age, accessibility, and professional context.

**Assessment: Adapt with limits.** A professional research context favors restrained tone over universal fun patterns.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### E068 Make playful form serve function where possible

Supplied advice: Cuteness and novelty become deeper when they also help the task.

Supplied agentic interpretation: Agents should prefer delight that communicates state, improves affordance, or supports comprehension over purely ornamental novelty.

**Assessment: Do not apply to this app.** Cute characters do not explain routing or improve capture reliability.

No corresponding product feature is claimed.

### E069 Design depth so pleasure survives familiarity

Supplied advice: Initial novelty often fades; rich designs can reveal more over repeated use.

Supplied agentic interpretation: Agents should distinguish first-use delight from long-term quality and include repeated-use evaluation before adding novelty-heavy interactions.

**Assessment: Apply or reinforce in this refactor.** Repeated use benefits from saved rules and clear ordering rather than novelty.

Implementation or retained safeguard: [SettingsWindow.Routing.cs](../../src/BeamKeep.App/SettingsWindow.Routing.cs), [RoutingEngine.cs](../../src/BeamKeep.Core/RoutingEngine.cs).

### E070 Create ongoing discoverability without instability

Supplied advice: Long-lived experiences offer layers that can be noticed over time.

Supplied agentic interpretation: Agents can support optional depth, shortcuts, and advanced capabilities while keeping core behavior stable and predictable.

**Assessment: Apply or reinforce in this refactor.** Shortcuts and detailed recovery remain discoverable without changing the core flow.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### E071 Use a relationship arc for emotional products

Supplied advice: Seductive design can entice, build a relationship, fulfill its promise, and end memorably.

Supplied agentic interpretation: Agentic products should interpret this ethically: promise only capabilities that can be delivered, sustain reliability, and make completion or exit satisfying.

**Assessment: Adapt with limits.** Completion is a truthful result, not a seductive relationship arc.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### E072 Treat sound as a first-class design material

Supplied advice: Sound strongly shapes emotion and can communicate state.

Supplied agentic interpretation: Agents should define auditory feedback intentionally, provide volume and mute controls, and ensure critical information is never sound-only.

**Assessment: Do not apply to this app.** The utility needs no audio feedback; all status remains textual.

No corresponding product feature is claimed.

### E073 Reduce unwanted noise

Supplied advice: Unpleasant and unnecessary sound causes stress and reduces effectiveness.

Supplied agentic interpretation: Autonomous systems should avoid excessive notification sounds and alarms, deduplicate events, and respect quiet contexts and user preferences.

**Assessment: Agree and preserve existing behavior.** Capture remains quiet and does not add notification sounds.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### E074 Design challenge for flow

Supplied advice: Deep engagement tends to occur when difficulty sits near the edge of capability - not boringly easy or frustratingly hard.

Supplied agentic interpretation: Agents can adapt guidance and complexity to user skill, but should not manipulate challenge merely to maximize time-on-task.

**Assessment: Do not apply to this app.** Do not add challenge mechanics to increase time spent configuring notes.

No corresponding product feature is claimed.

### E075 Expect anthropomorphism

Supplied advice: People naturally project motives and emotions onto responsive objects and software.

Supplied agentic interpretation: Agentic interfaces should assume users will infer agency and intention, so status, limitations, and authorship must be communicated clearly.

**Assessment: Adapt with limits.** Use factual system language so users need not infer motive or agency.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### E076 Use anthropomorphic cues carefully

Supplied advice: Human-like behavior can create delight and attachment, but it can also intensify anger when expectations are violated.

Supplied agentic interpretation: Agents should use social cues only when they improve understanding and never imply capabilities, empathy, or responsibility the system does not possess.

**Assessment: Do not apply to this app.** Humanlike personality would imply abilities this deterministic tool lacks.

No corresponding product feature is claimed.

### E077 Prevent frustration spirals

Supplied advice: Repeated failure can turn negative judgment into anger and rage.

Supplied agentic interpretation: Agentic systems should detect repeated unsuccessful actions, change strategy, offer recovery, and escalate rather than blindly retrying the same interaction.

**Assessment: Apply or reinforce in this refactor.** Offer specific fixes for busy, missing and invalid destinations instead of blind retries.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### E078 Build trust through repeated reliability

Supplied advice: Trust grows when a product performs according to expectations over time.

Supplied agentic interpretation: Autonomous agents should prioritize consistency, deterministic contracts where possible, and explicit uncertainty over occasional spectacular but unreliable success.

**Assessment: Agree and preserve existing behavior.** Keep verified writes, safe replay handling and stable IDs.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### E079 Support accurate mental models of trust

Supplied advice: Trust depends on the conceptual model and feedback users have about the system.

Supplied agentic interpretation: Agents should expose what they can do, what they cannot do, why actions were taken, and what evidence supports important claims.

**Assessment: Apply or reinforce in this refactor.** Explain local verification, remote-sync uncertainty and chooser behavior.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### E080 Use recovery to strengthen trust

Supplied advice: A system can become more trusted when it handles a failure transparently and competently.

Supplied agentic interpretation: Agents should treat incident recovery, rollback, and explanation as trust-building product behavior, not merely backend operations.

**Assessment: Apply or reinforce in this refactor.** Undo and stale-window recovery preserve work while explaining the outcome.

Implementation or retained safeguard: [ConfigurationEditor.cs](../../src/BeamKeep.Windows/ConfigurationEditor.cs), [ConfigurationStore.cs](../../src/BeamKeep.Windows/ConfigurationStore.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### E081 Protect users because ordinary trust is exploitable

Supplied advice: People tend to trust reasonable-seeming requests, which makes deception effective.

Supplied agentic interpretation: Agentic development should add anti-phishing, confirmation, provenance, and permission boundaries rather than assuming users will detect manipulation.

**Assessment: Agree and preserve existing behavior.** Retain strict message validation and browser-to-path isolation.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### E082 Design communication for emotional connection

Supplied advice: Much communication exists to maintain relationships, not merely exchange information.

Supplied agentic interpretation: Agents building collaboration tools should support presence, tone, acknowledgement, and social context instead of optimizing only information throughput.

**Assessment: Do not apply to this app.** BeamKeep is not a communication or presence tool.

No corresponding product feature is claimed.

### E083 Preserve emotional cues where useful

Supplied advice: Voice, timing, rhythm, and other cues carry emotional information.

Supplied agentic interpretation: Agents should retain meaningful communication context when summarizing or mediating messages, while clearly separating inference about emotion from fact.

**Assessment: Do not apply to this app.** Voice and social timing cues are outside text selection capture.

No corresponding product feature is claimed.

### E084 Treat interruption as a design cost

Supplied advice: One person’s useful connection can be another person’s disruptive interruption.

Supplied agentic interpretation: Notification systems should model urgency, recipient context, batching, quiet periods, and deferral rather than maximizing delivery immediacy.

**Assessment: Agree and preserve existing behavior.** A successful capture retains browser focus rather than opening another app automatically.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### E085 Respect limited attention

Supplied advice: Conscious attention is narrow and easily redirected.

Supplied agentic interpretation: Agentic UIs should reduce unnecessary context switching and avoid competing status surfaces, pop-ups, and unsolicited agent activity.

**Assessment: Apply or reinforce in this refactor.** Use stable navigation and keep the current research page central to capture.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### E086 Give users control over availability

Supplied advice: People need ways to manage when and how they can be reached.

Supplied agentic interpretation: Agents should support notification policies, delegation, scheduled contact, and “do not disturb” states that are honored across the system.

**Assessment: Do not apply to this app.** Availability policies are unnecessary without messaging or unsolicited notifications.

No corresponding product feature is claimed.

### E087 Separate design problems from social problems

Supplied advice: Some frustrations can be fixed by interface design; others arise from social norms or institutions.

Supplied agentic interpretation: Agents should diagnose the level of the problem before proposing a technical feature and explicitly flag issues that require policy or organizational change.

**Assessment: Adapt with limits.** Distinguish UI recovery from sync-provider and organizational responsibilities.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### E088 Use technology to restore control, not remove it

Supplied advice: The goal is rich interaction without surrendering control of one’s time and attention.

Supplied agentic interpretation: Autonomous features should be inspectable, interruptible, pausable, reversible, and bounded by user-defined permissions and schedules.

**Assessment: Agree and preserve existing behavior.** Capture is explicitly initiated; cancellation and choice remain user controlled.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### E089 Give autonomous systems action-guiding priorities

Supplied advice: Pure reasoning is insufficient for continuous autonomous action; value-like signals help resolve competing possibilities.

Supplied agentic interpretation: Agent architectures should encode goal priority, risk, urgency, confidence, resource limits, and stop conditions explicitly rather than hiding them in prompts.

**Assessment: Adapt with limits.** Use explicit routing and write policies, not a new autonomous planning subsystem.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### E090 Design machine affect for machine needs

Supplied advice: If machines use emotion-like control systems, they should fit machine requirements rather than copy human emotion literally.

Supplied agentic interpretation: Agents should use operational state variables such as risk, uncertainty, fatigue/resource pressure, and goal progress instead of theatrical human emotion as internal control.

**Assessment: Do not apply to this app.** Simulated machine emotion would add complexity without a capture benefit.

No corresponding product feature is claimed.

### E091 Make autonomous systems resource-aware

Supplied advice: Independent machines need to protect energy, maintenance, and operating capacity.

Supplied agentic interpretation: Software agents should track token/compute budgets, time, API quotas, memory, and tool health and adapt plans before exhausting critical resources.

**Assessment: Agree and preserve existing behavior.** Retain payload, note-size, chooser-time and response-size bounds.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### E092 Detect failures and degrade gracefully

Supplied advice: Autonomous systems should notice component failures and continue safely where possible.

Supplied agentic interpretation: Agentic systems need health checks, fallback tools, checkpoints, recovery paths, and explicit degraded modes rather than silent cascading failure.

**Assessment: Apply or reinforce in this refactor.** Connection and destination checks disclose degraded states without pretending success.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### E093 Expose internal state through legible signals

Supplied advice: Expression and body language can help people form a conceptual model of a robot’s state.

Supplied agentic interpretation: AI systems should show concise status, intent, progress, uncertainty, and blockers instead of simulating opaque confidence.

**Assessment: Apply or reinforce in this refactor.** Show checking, saved, rejected, partial and unknown states legibly.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### E094 Communicate capabilities and limitations

Supplied advice: Users should be able to tell what a machine can and cannot do.

Supplied agentic interpretation: Agents should disclose scope and constraints at the point of action and never let polished language imply authority or capability beyond evidence.

**Assessment: Apply or reinforce in this refactor.** Make local support and unsupported paths discoverable where relevant.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### E095 Use emotional expression to improve understanding, not deception

Supplied advice: Expressive machines can make interaction easier but also invite overinterpretation.

Supplied agentic interpretation: Any anthropomorphic or affective presentation should be subordinate to truthful system state and should not fabricate feelings, suffering, or certainty.

**Assessment: Do not apply to this app.** Emotional expression is not needed to communicate deterministic save results.

No corresponding product feature is claimed.

### E096 Do not mistake expression for understanding

Supplied advice: A machine can appear socially rich while lacking deep understanding.

Supplied agentic interpretation: Independent evaluation should test actual comprehension and task competence; human-like tone must never be used as evidence of reasoning quality.

**Assessment: Agree and preserve existing behavior.** Validate real execution rather than treating fluent copy as competence.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### E097 Interpret emotion sensors cautiously

Supplied advice: Physiological and behavioral signals are indirect and can have many causes.

Supplied agentic interpretation: Agentic systems should treat inferred emotion as uncertain, avoid consequential decisions from a single signal, and provide user correction or opt-out.

**Assessment: Do not apply to this app.** Do not add emotion sensors or consequential emotional inference.

No corresponding product feature is claimed.

### E098 Respond to emotion in context

Supplied advice: The same emotion can call for different responses depending on its cause and task.

Supplied agentic interpretation: Agents should not blindly optimize away frustration or anxiety; first determine whether it signals poor design, productive challenge, danger, or unrelated circumstances.

**Assessment: Adapt with limits.** Respond to the actual failure code rather than guessing the user's emotional state.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### E099 Allow productive frustration

Supplied advice: Some frustration is a normal part of learning and difficult problem solving.

Supplied agentic interpretation: Tutoring or coding agents should scaffold rather than immediately solve every difficulty, while detecting when frustration has become blocking or harmful.

**Assessment: Do not apply to this app.** Research capture should remove friction, not preserve difficulty as a lesson.

No corresponding product feature is claimed.

### E100 Stay within competence when users are distressed

Supplied advice: A machine that detects distress may not be qualified to resolve its cause.

Supplied agentic interpretation: Agentic products should provide bounded support and appropriate escalation rather than drifting into expert roles they cannot safely perform.

**Assessment: Do not apply to this app.** The app offers technical recovery, not distress diagnosis or expert support.

No corresponding product feature is claimed.

### E101 Assume users can form strong emotional bonds with simple systems

Supplied advice: Even shallow conversational systems can provoke intense emotional reactions.

Supplied agentic interpretation: Agent designers should treat attachment and perceived relationship as foreseeable effects and avoid exploiting dependency or misrepresenting reciprocity.

**Assessment: Do not apply to this app.** No conversational relationship or attachment mechanism is introduced.

No corresponding product feature is claimed.

### E102 Be transparent about artificial social behavior

Supplied advice: People are trusting and may attribute mind and intention to conversational behavior.

Supplied agentic interpretation: Agents should preserve clear identity as software, disclose automation where relevant, and avoid deceptive impersonation or false claims of human experience.

**Assessment: Agree and preserve existing behavior.** The interface identifies a local software companion without human impersonation.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### E103 Use social-emotional interfaces as system images

Supplied advice: Well-designed affective cues can explain motivation, progress, and trouble.

Supplied agentic interpretation: In multi-agent tools, human-facing summaries should translate internal state into understandable signals without exposing unnecessary chain-of-thought or fabricating emotion.

**Assessment: Adapt with limits.** Translate operational states into plain text, without fabricated social cues.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### E104 Use scenarios to explore autonomous-system dilemmas

Supplied advice: Detailed fictional or simulated scenarios can expose conflicts that abstract rules miss.

Supplied agentic interpretation: Agentic development should run scenario-based safety reviews and adversarial simulations before deploying new autonomous capabilities.

**Assessment: Agree and preserve existing behavior.** Use capture, lock, replay, cancellation and stale-settings scenarios for validation.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### E105 Prioritize human safety over obedience

Supplied advice: Norman uses Asimov’s hierarchy to discuss safety taking precedence over following commands.

Supplied agentic interpretation: Autonomous agents need explicit safety and policy constraints that cannot be casually overridden by task instructions or user pressure.

**Assessment: Adapt with limits.** Protect user files through safe writes; do not invent a robot ethics engine.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### E106 Use multiple safeguards

Supplied advice: Systems that can cause harm should have redundant mechanisms to prevent unsafe actions.

Supplied agentic interpretation: High-impact agents should combine permission boundaries, validation, sandboxing, rate limits, monitoring, and independent release gates rather than rely on one prompt rule.

**Assessment: Agree and preserve existing behavior.** Keep protocol, configuration, path, handle and replay safeguards in combination.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### E107 Consider harm through inaction

Supplied advice: Safety is not only about avoiding harmful acts; failure to act can also cause harm.

Supplied agentic interpretation: Agents should define duties to alert, stop, back up, escalate, or preserve state when omission would predictably create serious loss.

**Assessment: Agree and preserve existing behavior.** Unknown outcomes warn against duplication and invalid settings are preserved.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### E108 Infer intent cautiously

Supplied advice: Literal instructions may not always match what a person actually intends.

Supplied agentic interpretation: Agents may clarify or infer intent for low-risk ambiguity, but high-impact deviations from explicit commands require confirmation or a clearly defined safety policy.

**Assessment: Adapt with limits.** Explicit note and folder pickers avoid guessing which destination was intended.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### E109 Define override policy explicitly

Supplied advice: Human override is useful, but overriding safeguards can itself create risk.

Supplied agentic interpretation: Agentic systems should distinguish ordinary user control from privileged safety override and log, authorize, and constrain the latter.

**Assessment: Agree and preserve existing behavior.** Do not introduce a switch that bypasses filesystem safety checks.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### E110 Build self-awareness of operational state

Supplied advice: More capable autonomous systems need knowledge of their own state, activity, intentions, and limitations.

Supplied agentic interpretation: Agents should maintain explicit state models, task history, permissions, uncertainty, and current commitments that can be inspected by orchestrators and reviewers.

**Assessment: Adapt with limits.** Track editor snapshots and revisions; no speculative autonomous self-model is added.

Implementation or retained safeguard: [ConfigurationEditor.cs](../../src/BeamKeep.Windows/ConfigurationEditor.cs), [ConfigurationStore.cs](../../src/BeamKeep.Windows/ConfigurationStore.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### E111 Communicate intentions in cooperative systems

Supplied advice: Cooperative robots need communication of intentions, current state, and progress.

Supplied agentic interpretation: Multi-agent software should use structured task contracts and shared verified artifacts rather than opaque free-form cross-agent persuasion.

**Assessment: Adapt with limits.** Explicit module contracts suffice without multi-agent communication infrastructure.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### E112 Do not assume central control is always best

Supplied advice: Complex systems can coordinate through distributed interactions rather than one controlling authority.

Supplied agentic interpretation: Use decentralized agents when tasks are genuinely separable, but define ownership, conflict resolution, and a shared source of truth.

**Assessment: Do not apply to this app.** A distributed agent topology is not part of this desktop utility.

No corresponding product feature is claimed.

### E113 Make goal conflicts explicit

Supplied advice: Safety, obedience, self-preservation, and broader consequences can conflict.

Supplied agentic interpretation: Agent architectures should encode priority ordering and escalation rules instead of leaving conflict resolution to improvised natural-language reasoning.

**Assessment: Agree and preserve existing behavior.** Prefer preserving notes and reporting uncertainty over falsely confirming saves.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### E114 Establish ethical procedures before deployment

Supplied advice: Norman argues it is not too early to prepare for moral, legal, and ethical problems of capable machines.

Supplied agentic interpretation: Teams should create governance, misuse cases, audit trails, escalation paths, and accountability before increasing autonomy, not after an incident.

**Assessment: Defer pending need or evidence.** Production governance remains part of the release plan, not a UI-only claim.

No corresponding product feature is claimed.

### E115 Maintain meaningful human oversight

Supplied advice: Powerful autonomous machines should remain oriented toward human needs and subject to oversight.

Supplied agentic interpretation: Oversight should be operational: humans need visibility, intervention points, shutdown/rollback authority, and enough evidence to judge what the agent did.

**Assessment: Apply or reinforce in this refactor.** Rules, previews, choices and undo make configuration inspectable and controllable.

Implementation or retained safeguard: [SettingsWindow.Routing.cs](../../src/BeamKeep.App/SettingsWindow.Routing.cs), [RoutingEngine.cs](../../src/BeamKeep.Core/RoutingEngine.cs).

### E116 Use AI as a partner where strengths differ

Supplied advice: Norman anticipates partnerships in which humans synthesize and judge while machines search large information spaces precisely.

Supplied agentic interpretation: Agentic workflows should allocate tasks by comparative strength and preserve human judgment for ambiguous, value-laden, or high-consequence decisions.

**Assessment: Adapt with limits.** The user organizes research; software performs explicit transfers reliably.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### E117 Do not treat social problems as technical problems

Supplied advice: Technology alone cannot solve inequity, politics, or malicious human intent.

Supplied agentic interpretation: Agents should state when a requested outcome depends on policy, incentives, institutions, or human behavior rather than inventing a software-only solution.

**Assessment: Do not apply to this app.** No claim is made to solve social problems through note capture.

No corresponding product feature is claimed.

### E118 Plan responsibility for autonomous harm

Supplied advice: Increasing autonomy raises questions of fault, maintenance, liability, and recourse.

Supplied agentic interpretation: Every autonomous production system should have identifiable owners, provenance, logs, incident procedures, and clear responsibility for approval and operation.

**Assessment: Defer pending need or evidence.** Operational ownership and incident duties require a production release process.

No corresponding product feature is claimed.

### E119 Design for graceful aging

Supplied advice: Objects can gain emotional value when wear and history become meaningful rather than merely looking damaged.

Supplied agentic interpretation: Digital products should preserve meaningful history, annotations, provenance, and continuity when appropriate instead of constantly resetting the user’s relationship with the product.

**Assessment: Agree and preserve existing behavior.** Preserve note content and provenance through the redesign.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### E120 Prefer meaningful personalization to endless settings

Supplied advice: More customization options can make a system harder to understand and use.

Supplied agentic interpretation: Agents should prefer adaptive defaults, modular composition, and a few high-value controls over sprawling preference panels.

**Assessment: Apply or reinforce in this refactor.** Offer three meaningful save modes instead of a sprawling settings collection.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### E121 Build customization from simple pieces

Supplied advice: Norman argues that good customization often comes from combining simple components rather than adding complexity.

Supplied agentic interpretation: Agentic software should expose composable primitives and reusable workflows so users can create their own arrangements without navigating hundreds of special cases.

**Assessment: Apply or reinforce in this refactor.** Compose destinations, rules and stable write-mode metadata.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### E122 Let users appropriate the product

Supplied advice: People make things personal by choosing, arranging, modifying, and using them in their own ways.

Supplied agentic interpretation: Agents should leave room for user-created workflows, shortcuts, templates, layouts, and conventions instead of rigidly prescribing one “optimal” path.

**Assessment: Apply or reinforce in this refactor.** Users can organize folders and existing notes through their own routing rules.

Implementation or retained safeguard: [SettingsWindow.Routing.cs](../../src/BeamKeep.App/SettingsWindow.Routing.cs), [RoutingEngine.cs](../../src/BeamKeep.Core/RoutingEngine.cs).

### E123 Do not confuse mass customization with emotional attachment

Supplied advice: Choosing from predefined variants does not necessarily create personal meaning.

Supplied agentic interpretation: Agents should not claim that personalization alone creates loyalty; meaningful attachment depends on sustained experience, ownership, and relevance.

**Assessment: Adapt with limits.** Destination naming supports organization without promising emotional attachment.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### E124 Support modification where safe

Supplied advice: Changing a purchased product is a common way people make it their own.

Supplied agentic interpretation: Software should offer extension points, scripting, plugins, APIs, or safe configuration where these increase agency without undermining security or reliability.

**Assessment: Adapt with limits.** Keep validated data-driven configuration; defer arbitrary scripts and plugins.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### E125 Recognize everyday arrangement as design

Supplied advice: People continually design by choosing where things go and how they are used.

Supplied agentic interpretation: Agentic tools should support lightweight reconfiguration and learn from user-created arrangements instead of treating deviation from defaults as error.

**Assessment: Apply or reinforce in this refactor.** Rule ordering and destination choice make everyday arrangement practical.

Implementation or retained safeguard: [SettingsWindow.Routing.cs](../../src/BeamKeep.App/SettingsWindow.Routing.cs), [RoutingEngine.cs](../../src/BeamKeep.Core/RoutingEngine.cs).

### E126 Create conditions for attachment, not manufactured attachment

Supplied advice: Designers can make products pleasurable, but personal bonding ultimately comes from the user’s own history and meaning.

Supplied agentic interpretation: Agents should avoid manipulative “relationship” optimization and instead earn attachment through usefulness, reliability, respectful continuity, and user control.

**Assessment: Do not apply to this app.** Do not optimize for manufactured bonding or dependency.

No corresponding product feature is claimed.

### E127 Support identity and community expression

Supplied advice: Personal spaces and communication tools can become extensions of the self and gateways to community.

Supplied agentic interpretation: Agentic platforms should support expression and community while giving users strong control over visibility, data ownership, moderation, and portability.

**Assessment: Adapt with limits.** Local portable notes support ownership; community features are outside scope.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### E128 Treat emotional value as a legitimate design goal

Supplied advice: Norman closes by arguing that emotional value can enrich everyday life alongside usefulness and beauty.

Supplied agentic interpretation: Autonomous development should include emotional quality in product evaluation, but always subordinate persuasion and attachment techniques to user autonomy and well-being.

**Assessment: Adapt with limits.** Calm, understandable design is valuable without measuring or manipulating attachment.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

## Designing Interfaces

### I001 Know your audience

Supplied advice: Design from a concrete understanding of the people who will use the product; you are not the user.

Supplied agentic interpretation: Essential - an autonomous agent should build a user/context model from requirements, research, analytics, and examples before making UI decisions, and surface uncertainty rather than inventing a generic user.

**Assessment: Apply or reinforce in this refactor.** Use the stated researcher workflow rather than an invented generic audience.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### I002 Treat interaction as a conversation

Supplied advice: Give continuous, understandable feedback so users know what the system heard, is doing, and what can happen next.

Supplied agentic interpretation: Essential - agents should specify observable states for every meaningful action (idle, working, success, error, next step) and verify them in interaction tests.

**Assessment: Apply or reinforce in this refactor.** Show what actions accepted, changed or could not save.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### I003 Match content and functionality to the audience

Supplied advice: Use vocabulary, complexity, freedom, and guidance appropriate to users' knowledge, motivation, and context.

Supplied agentic interpretation: Strong - an agent should adapt labels, density, defaults, and guidance to the intended audience instead of blindly applying a fashionable UI style.

**Assessment: Apply or reinforce in this refactor.** Use folders, notes and websites in product language; explain technical terms separately.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### I004 Design for the expected skill level

Supplied advice: Balance learnability for newcomers with efficiency for frequent and expert users.

Supplied agentic interpretation: Strong - agents should classify likely novice/intermediate/expert usage and provide progressive power such as shortcuts without making basic flows depend on expertise.

**Assessment: Apply or reinforce in this refactor.** Provide first-use guidance while preserving the shortcut for frequent capture.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### I005 Design for user goals, not interface tasks

Supplied advice: Treat the interface as a means to the user's real outcome, not as the goal itself.

Supplied agentic interpretation: Essential - agentic development should trace each feature to an outcome and remove interaction steps that exist only because of implementation convenience.

**Assessment: Apply or reinforce in this refactor.** The outcome is a useful passage in a note, not time spent in settings.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### I006 Ask why until the real problem is clear

Supplied advice: Question requested features repeatedly to uncover the underlying need before designing the solution.

Supplied agentic interpretation: Essential - requirement agents should separate stated solutions from underlying goals and generate alternatives before committing code.

**Assessment: Adapt with limits.** The user's prior clarification supplies purpose; repeatedly asking why would add friction.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### I007 Solve the right problem before polishing the solution

Supplied advice: A well-designed interface is still wrong if it optimizes the wrong task or forces unnecessary work.

Supplied agentic interpretation: Essential - autonomous agents need an explicit problem-validation gate before optimization, styling, or large implementation work.

**Assessment: Agree and preserve existing behavior.** Preserve working capture before styling the configuration screens.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### I008 Ground design in empirical user research

Supplied advice: Use observation, interviews, and quantitative evidence to understand goals, vocabulary, behavior, and context.

Supplied agentic interpretation: Essential when evidence is available - agents should prefer real user evidence over model priors and mark synthetic personas or simulated feedback as hypotheses.

**Assessment: Defer pending need or evidence.** Broader user research is not available and must not be invented.

No corresponding product feature is claimed.

### I009 Use direct observation for discovery

Supplied advice: Observe and interview users in the real context of use to learn what they actually do and why.

Supplied agentic interpretation: Strong - an agent can analyze recordings, logs, support cases, or field notes, but should not pretend that generated personas are equivalent to direct observation.

**Assessment: Adapt with limits.** Use actual app observations and earlier demonstrations, without calling them field studies.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### I010 Use case studies for depth and extremes

Supplied advice: Study a few representative or extreme users deeply when detailed context matters.

Supplied agentic interpretation: Useful - agents should use case studies to discover edge conditions and workflows, while avoiding overgeneralizing from a tiny sample.

**Assessment: Adapt with limits.** The supplied X/Y research scenario guides the design, without population claims.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### I011 Use surveys carefully for breadth

Supplied advice: Use well-designed surveys to validate patterns across many users, recognizing that question and sample design matter.

Supplied agentic interpretation: Conditional - agents may analyze survey data, but survey generation and interpretation should include bias checks, sampling assumptions, and uncertainty.

**Assessment: Defer pending need or evidence.** No survey is needed to implement this authorized refactor.

No corresponding product feature is claimed.

### I012 Use personas to keep design focused

Supplied advice: Turn research into representative user models that keep goals, tasks, and skill levels visible during design.

Supplied agentic interpretation: Useful - agent workflows can maintain evidence-linked personas as constraints, but should not let fictional details override actual data.

**Assessment: Adapt with limits.** Keep a task-based novice researcher model without fictional demographic detail.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### I013 Distinguish design research from marketing research

Supplied advice: Define users primarily by task goals and behaviors, not merely by buyer segments or demographics.

Supplied agentic interpretation: Strong - agentic systems should optimize product behavior for users' jobs and contexts, while keeping commercial segmentation as separate evidence.

**Assessment: Apply or reinforce in this refactor.** Organize around capture and note organization rather than buyer categories.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### I014 Safe Exploration

Supplied advice: Let users try things, recover, and back out without disproportionate cost or fear.

Supplied agentic interpretation: Essential - agents should design destructive actions with undo, cancel, preview, checkpoints, or confirmation proportional to risk, then test recovery paths as first-class behavior.

**Assessment: Apply or reinforce in this refactor.** Preview, native cancellation, explicit removal and settings undo support exploration.

Implementation or retained safeguard: [ConfigurationEditor.cs](../../src/BeamKeep.Windows/ConfigurationEditor.cs), [ConfigurationStore.cs](../../src/BeamKeep.Windows/ConfigurationStore.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### I015 Instant Gratification

Supplied advice: Give users a meaningful success experience quickly instead of demanding long setup before value appears.

Supplied agentic interpretation: Strong - autonomous agents should prioritize the shortest valuable path and defer nonessential configuration; measure time-to-first-success in acceptance tests.

**Assessment: Apply or reinforce in this refactor.** Make the first destination the obvious starting action.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### I016 Satisficing

Supplied advice: Assume users will choose the first option that looks good enough, so make likely successful actions obvious and understandable.

Supplied agentic interpretation: Strong - agents should optimize default paths and call-to-action clarity rather than expecting users to inspect every option; usability checks should test scan behavior and misselection risk.

**Assessment: Apply or reinforce in this refactor.** Explain the default create mode and the existing-note alternative clearly.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### I017 Changes in Midstream

Supplied advice: Allow users to change goals, leave a task, and resume or redirect without losing unnecessary work.

Supplied agentic interpretation: Essential - agent implementations should preserve state, support re-entry, and avoid workflow traps; test interruption and goal-switch scenarios, not only straight-line completion.

**Assessment: Apply or reinforce in this refactor.** Preserve destination and rule drafts across page navigation.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### I018 Deferred Choices

Supplied advice: Postpone nonessential decisions and inputs until they become necessary or the user has enough information.

Supplied agentic interpretation: Strong - agents should classify fields and decisions as required-now versus deferrable, reducing early friction while validating that deferred choices remain discoverable later.

**Assessment: Apply or reinforce in this refactor.** Show only the chosen save mode's detail before opening native pickers.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### I019 Incremental Construction

Supplied advice: Support creation through small edits, continuous feedback, revision, and partial progress rather than one perfect linear pass.

Supplied agentic interpretation: Essential - this maps directly to agentic development: build small slices, render/run them, inspect evidence, and iterate instead of generating a large UI in one shot.

**Assessment: Apply or reinforce in this refactor.** Refactor runnable slices and inspect them before producing the guide.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### I020 Habituation

Supplied advice: Preserve consistent meanings for repeated gestures, shortcuts, and control locations so learned behavior remains reliable.

Supplied agentic interpretation: Essential - agents should treat established platform and product conventions as contracts; visual or interaction refactors need regression checks for shortcut, gesture, and control consistency.

**Assessment: Agree and preserve existing behavior.** Keep Ctrl+Shift+Y and the browser context-menu action unchanged.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### I021 Microbreaks

Supplied advice: Design short, resumable activities that deliver value during brief periods of attention and load useful content quickly.

Supplied agentic interpretation: Conditional but valuable - agents should optimize relevant mobile flows for fast resume, quick triage, and early useful rendering when the product is likely to be used in short sessions.

**Assessment: Adapt with limits.** Capture supports short research interruptions without a mobile-specific redesign.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### I022 Spatial Memory

Supplied advice: Keep important objects and controls in stable locations and avoid rearranging familiar structures without a reason.

Supplied agentic interpretation: Strong - agents should preserve spatial consistency across screens and releases, and visual regression tests should detect unintended movement of high-frequency controls.

**Assessment: Apply or reinforce in this refactor.** Keep navigation and common controls in stable locations.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### I023 Prospective Memory

Supplied advice: Help users remember future intentions by providing visible reminders, saved markers, or cues at the right time.

Supplied agentic interpretation: Strong - agents should encode pending intentions as persistent, contextual state rather than relying on users' memory; notifications and reminders should remain controllable and non-spammy.

**Assessment: Agree and preserve existing behavior.** Retain a pending destination choice with its original expiry deadline.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### I024 Streamlined Repetition

Supplied advice: Reduce repeated work with batching, repeat actions, shortcuts, templates, or automation.

Supplied agentic interpretation: Essential for agentic software - agents should detect repetitive user flows and propose safe batching or automation, while preserving preview, scope visibility, and rollback for bulk actions.

**Assessment: Agree and preserve existing behavior.** Saved routes remove repeated destination selection; no unsafe bulk capture is added.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### I025 Keyboard Only

Supplied advice: Ensure every important operation can be performed without a pointing device, with logical focus movement and shortcuts.

Supplied agentic interpretation: Essential - autonomous UI agents should include keyboard accessibility and focus-order tests by default, not treat them as optional polish.

**Assessment: Apply or reinforce in this refactor.** Use native keyboard controls, labels, access keys and visible focus.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### I026 Social Media, Social Proof, and Collaboration

Supplied advice: Use social signals and collaboration features when they genuinely help users decide, learn, coordinate, or contribute.

Supplied agentic interpretation: Conditional - agents should add social proof only with evidence of product value and must guard privacy, manipulation, popularity bias, abuse, and misleading aggregate signals.

**Assessment: Do not apply to this app.** Social proof and collaboration do not improve this local capture workflow.

No corresponding product feature is claimed.

### I027 Separate information from presentation

Supplied advice: Model the information independently from how any particular screen renders it.

Supplied agentic interpretation: Essential - this improves agentic changeability: agents can alter layouts, channels, or devices without corrupting the underlying content model.

**Assessment: Apply or reinforce in this refactor.** Settings state and guarded persistence are separated from WPF presentation.

Implementation or retained safeguard: [ConfigurationEditor.cs](../../src/BeamKeep.Windows/ConfigurationEditor.cs), [ConfigurationStore.cs](../../src/BeamKeep.Windows/ConfigurationStore.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### I028 Organize content with a coherent classification scheme

Supplied advice: Choose categories or dimensions that cover the space cleanly and minimize overlap or ambiguity.

Supplied agentic interpretation: Strong - agents should infer and test the information architecture explicitly, using mutually exclusive/collectively exhaustive groupings only where the domain actually supports them.

**Assessment: Apply or reinforce in this refactor.** Separate overview, destinations, website rules, browser setup and recovery.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### I029 Keep frequently used items visible

Supplied advice: Expose common content and actions instead of hiding them behind unnecessary navigation.

Supplied agentic interpretation: Strong - agents should use usage frequency and task criticality as evidence for prominence, not merely visual preference.

**Assessment: Apply or reinforce in this refactor.** Keep these primary tasks visible in the sidebar.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### I030 Break complex jobs into understandable steps

Supplied advice: Chunk long or difficult workflows into a sequence users can understand and complete.

Supplied agentic interpretation: Strong but conditional - agents should split flows when sequencing reduces cognitive load, while avoiding artificial wizards for tasks better handled on one screen.

**Assessment: Apply or reinforce in this refactor.** Native pickers show the real two-step vault-then-target sequence.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### I031 Design for multiple channels and screen sizes

Supplied advice: Expect content and workflows to move across devices and widths rather than assuming one fixed canvas.

Supplied agentic interpretation: Essential - agents should treat responsiveness and channel constraints as acceptance criteria and test multiple representative viewport/input combinations.

**Assessment: Adapt with limits.** Check the supported desktop minimum size and the compact popup; mobile remains future work.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### I032 Use a system of screen types

Supplied advice: Distinguish overview, focus, creation, and single-task screens so each screen has a clear purpose.

Supplied agentic interpretation: Strong - agents can use screen-role classification to prevent one page from becoming an undifferentiated mix of browsing, editing, and execution.

**Assessment: Apply or reinforce in this refactor.** The overview orients, destinations configure, and rules preview routing.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### I033 Feature, Search, and Browse

Supplied advice: Give users complementary ways to discover content: highlight important items, support direct search, and allow browsing.

Supplied agentic interpretation: Strong - agents should select discovery modes from information scale and user intent, then test that search and browse lead to the same canonical content without inconsistent states.

**Assessment: Adapt with limits.** Filter longer destination lists by name; there is no research-content search feature.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### I034 Mobile Direct Access

Supplied advice: Provide fast entry to high-value mobile functions or content without forcing users through the full navigation hierarchy.

Supplied agentic interpretation: Strong - agents should use deep links, widgets, shortcuts, or direct routes only for genuinely frequent actions and verify authentication, state restoration, and safe fallback.

**Assessment: Do not apply to this app.** Mobile direct access is outside the Windows-first scope.

No corresponding product feature is claimed.

### I035 Streams and Feeds

Supplied advice: Present time-ordered or continuously changing items in a scannable stream with clear recency and update behavior.

Supplied agentic interpretation: Conditional - agents should use feeds only where time/order is meaningful, make ranking rules understandable, preserve position, and test pagination/refresh without duplication or loss.

**Assessment: Do not apply to this app.** A feed would expose capture history without a demonstrated need.

No corresponding product feature is claimed.

### I036 Media Browser

Supplied advice: Let users scan and inspect media through visual previews, grouping, and focused viewing.

Supplied agentic interpretation: Strong for media-heavy products - agents should prioritize representative thumbnails, fast preview, metadata, and accessible alternatives rather than forcing file-name-based navigation.

**Assessment: Do not apply to this app.** The app does not browse media collections.

No corresponding product feature is claimed.

### I037 Dashboard

Supplied advice: Summarize important status, metrics, and actions in one high-level view that supports quick monitoring and drill-down.

Supplied agentic interpretation: Strong but easy to misuse - agents should derive dashboard content from decisions users need to make, not from every available metric; each card should have provenance and a clear next action or interpretation.

**Assessment: Apply or reinforce in this refactor.** Show actual destination counts, enabled-rule counts and fallback choice.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### I038 Canvas Plus Palette

Supplied advice: Give creators a central workspace for the artifact and place tools around it without overwhelming the work itself.

Supplied agentic interpretation: Strong - agents should keep the primary artifact dominant, group tools by task, and verify that tool state, selection, undo, and focus remain understandable during complex editing.

**Assessment: Do not apply to this app.** BeamKeep is a transfer utility, not an editing canvas.

No corresponding product feature is claimed.

### I039 Wizard

Supplied advice: Guide users through a constrained sequence when a task is complex, infrequent, or order-dependent.

Supplied agentic interpretation: Conditional - agents should choose a wizard only when sequencing materially reduces errors; they should support back/cancel, preserve entered state, show progress, and avoid over-fragmenting simple work.

**Assessment: Adapt with limits.** Use native two-step selection rather than an artificial multi-page wizard.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### I040 Settings Editor

Supplied advice: Centralize persistent preferences and organize them into discoverable, meaningful groups.

Supplied agentic interpretation: Strong - agents should separate settings from one-time actions, provide safe defaults, searchable labels where scale demands it, and migration tests when settings schemas change.

**Assessment: Apply or reinforce in this refactor.** Keep settings grouped and discoverable, with reload and bounded undo.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### I041 Alternative Views

Supplied advice: Offer different representations of the same underlying information when different tasks benefit from different perspectives.

Supplied agentic interpretation: Strong - agents should share one data model across views, preserve selection/filter state where sensible, and verify semantic equivalence instead of duplicating logic per view.

**Assessment: Adapt with limits.** The guide explains the same model; duplicate data views are unnecessary.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### I042 Many Workspaces

Supplied advice: Support multiple independent working contexts when users need to switch among tasks, documents, or projects.

Supplied agentic interpretation: Conditional - agents should isolate workspace state and make switching/restoration explicit; this is especially useful when autonomy must avoid cross-context contamination.

**Assessment: Adapt with limits.** Multiple destinations support projects without a new workspace subsystem.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### I043 Help Systems

Supplied advice: Provide help that is easy to find, contextual, task-oriented, and proportionate to the user's problem.

Supplied agentic interpretation: Strong - agents should generate help from verified product behavior and connect it to UI context; stale model-generated help is worse than concise, tested guidance.

**Assessment: Apply or reinforce in this refactor.** Provide setup, recovery, concepts and an illustrated task guide.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### I044 Tags

Supplied advice: Use flexible labels to let items belong to multiple user-meaningful categories without forcing one rigid hierarchy.

Supplied agentic interpretation: Conditional - agents should prefer tags for cross-cutting classification, but constrain vocabulary when uncontrolled synonym growth would make retrieval worse.

**Assessment: Defer pending need or evidence.** Tag extraction and note metadata templates require separate product requirements.

No corresponding product feature is claimed.

### I045 Design navigation structure before visual styling

Supplied advice: Solve how users move through the information and task space independently from decorative treatment.

Supplied agentic interpretation: Essential - architecture and navigation agents should validate routes, hierarchy, and recovery paths before visual polish.

**Assessment: Apply or reinforce in this refactor.** Define page roles and workflow before selecting the visual treatment.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### I046 Minimize navigation cognitive load and distance

Supplied advice: Keep choices understandable and important destinations reasonably close in interaction cost.

Supplied agentic interpretation: Strong - autonomous agents should measure depth, backtracking, and route complexity, and simplify paths that require avoidable memory or repeated decisions.

**Assessment: Apply or reinforce in this refactor.** All main tasks remain one sidebar action away.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### I047 Clear Entry Points

Supplied advice: Make the main starting choices on a screen visually distinct so users immediately know how to begin.

Supplied agentic interpretation: Strong - agents should derive entry points from top user intents and verify prominence through rendered hierarchy checks rather than simply adding more buttons.

**Assessment: Apply or reinforce in this refactor.** The overview makes the first destination and browser setup visible.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### I048 Menu Page

Supplied advice: Use a dedicated menu screen when users need to choose among a manageable set of destinations or tasks.

Supplied agentic interpretation: Conditional - agents should use it when a hub simplifies navigation, but avoid adding an extra hop when direct access is clearer.

**Assessment: Adapt with limits.** Use a useful overview hub without forcing it before every capture.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### I049 Pyramid

Supplied advice: Provide several paths between overview and detail so users can move through related levels without a single rigid route.

Supplied agentic interpretation: Conditional - agents should adopt this only when content has meaningful cross-links and hierarchy; graph/navigation tests should guard against loops, dead ends, and disorientation.

**Assessment: Adapt with limits.** Connect overview, related settings and recovery; no complex content hierarchy exists.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### I050 Modal Panel

Supplied advice: Temporarily focus attention on a bounded task or decision while visually retaining the parent context.

Supplied agentic interpretation: Use cautiously - agents should reserve modality for tasks that truly require focus, ensure keyboard/focus trapping is correct, and always provide an obvious escape or completion path.

**Assessment: Agree and preserve existing behavior.** Reserve modality for native selection and consequential removal confirmation.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### I051 Deep Links

Supplied advice: Allow direct links to meaningful internal destinations, not only the application's home or top level.

Supplied agentic interpretation: Essential for modern products - agents should make important states addressable, permission-safe, and restorable, with graceful handling when a link is stale or the user is unauthenticated.

**Assessment: Defer pending need or evidence.** Internal application deep links are not needed for this small settings surface.

No corresponding product feature is claimed.

### I052 Escape Hatch

Supplied advice: Give users a predictable way to leave the current depth or state and return to a safe, familiar place.

Supplied agentic interpretation: Essential - autonomous agents should include recovery navigation in complex flows and test it from every modal, deep route, and error state.

**Assessment: Apply or reinforce in this refactor.** Stable navigation and native Cancel provide predictable escape paths.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### I053 Fat Menus

Supplied advice: Use large, structured menus to expose many related destinations without forcing repeated hierarchical drilling.

Supplied agentic interpretation: Conditional - agents should choose this for broad information spaces only when grouping remains scannable; accessibility, responsive behavior, and overload must be tested.

**Assessment: Do not apply to this app.** Five primary settings pages do not justify a large menu structure.

No corresponding product feature is claimed.

### I054 Sitemap Footer

Supplied advice: Use the footer as a stable secondary map for important site-wide destinations and reference links.

Supplied agentic interpretation: Useful - agents can treat it as resilient utility navigation, but should not hide critical primary tasks there or duplicate an unmaintainable link dump.

**Assessment: Adapt with limits.** Sidebar utilities serve desktop navigation; a website sitemap footer is unnecessary.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### I055 Sign-In Tools

Supplied advice: Keep account, sign-in/out, profile, help, and related personal utilities in a predictable, consistent area.

Supplied agentic interpretation: Strong - agents should standardize account utilities across screens, make session state unambiguous, and test security-sensitive transitions such as sign-out and account switching.

**Assessment: Do not apply to this app.** The local app requires no account or sign-in tools.

No corresponding product feature is claimed.

### I056 Progress Indicator

Supplied advice: Show users where they are in a multi-step process and how much remains.

Supplied agentic interpretation: Essential for long flows - agents should compute progress from actual workflow state, not decorative percentages, and verify that backtracking or branching does not make the indicator lie.

**Assessment: Apply or reinforce in this refactor.** Picker titles state Step 1 of 2 and Step 2 of 2 from the actual flow.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### I057 Breadcrumbs

Supplied advice: Show the current location within a hierarchy and provide links to meaningful ancestors.

Supplied agentic interpretation: Strong for hierarchical content - agents should generate breadcrumbs from canonical navigation data so labels and routes cannot drift from the real structure.

**Assessment: Do not apply to this app.** Flat settings navigation does not need hierarchical breadcrumbs.

No corresponding product feature is claimed.

### I058 Annotated Scroll Bar

Supplied advice: Enrich scrolling with location or content markers so users can orient themselves within long documents or data.

Supplied agentic interpretation: Conditional - agents should apply this when long-scroll navigation has meaningful landmarks, ensuring markers are accessible and synchronized with content changes.

**Assessment: Defer pending need or evidence.** Annotated scrollbars need evidence of difficult long-list navigation.

No corresponding product feature is claimed.

### I059 Animated Transition

Supplied advice: Use motion to explain state changes, preserve orientation, confirm input, or soften otherwise disorienting transitions.

Supplied agentic interpretation: Strong when restrained - agents should attach animation to a communicative purpose, respect reduced-motion settings, and test timing so motion never blocks task completion.

**Assessment: Do not apply to this app.** No animation is needed; it would complicate reduced-motion behavior.

No corresponding product feature is claimed.

### I060 Build a clear visual hierarchy

Supplied advice: Use size, position, contrast, spacing, alignment, and grids so importance and next actions are apparent.

Supplied agentic interpretation: Essential for UI agents - generate a hierarchy from task priority first, then use screenshot/vision checks to verify that the rendered result communicates it.

**Assessment: Apply or reinforce in this refactor.** Use a deliberate heading ladder and clear primary actions.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### I061 Use grouping and visual flow deliberately

Supplied advice: Apply proximity, similarity, continuity, closure, and controlled focal points to show relationships and guide scanning.

Supplied agentic interpretation: Strong - agents should translate semantic groups into consistent spatial/visual groups and use rendered inspection rather than assuming CSS structure produces the intended perception.

**Assessment: Apply or reinforce in this refactor.** Group each destination, rule and related form by its actual task boundary.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### I062 Reveal complexity progressively

Supplied advice: Enable or disclose controls and details only when they become relevant, rather than presenting everything at once.

Supplied agentic interpretation: Strong - agentic systems should model UI state transitions explicitly and verify that hidden controls remain discoverable when they become actionable.

**Assessment: Apply or reinforce in this refactor.** Save-mode details change with selection and technical help is expandable.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### I063 Visual Framework

Supplied advice: Reuse a consistent layout, typography, spacing, and visual structure across screens while allowing content-specific variation.

Supplied agentic interpretation: Essential - agents should encode this in design tokens, templates, and components, then use visual regression checks to prevent cross-screen drift.

**Assessment: Apply or reinforce in this refactor.** Share controls, spacing, typography and state cues across screens.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### I064 Center Stage

Supplied advice: Give the primary content or task the dominant central space and demote secondary tools and information.

Supplied agentic interpretation: Strong - agents should identify the screen's primary job explicitly before layout generation and verify that secondary chrome does not visually compete with it.

**Assessment: Apply or reinforce in this refactor.** The task form occupies the main area and utilities remain secondary.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### I065 Grid of Equals

Supplied advice: Present peer items with equal visual weight in a regular grid when none deserves priority.

Supplied agentic interpretation: Strong for comparable items - agents should ensure equal semantics really exist; otherwise a uniform grid can hide meaningful priority or hierarchy.

**Assessment: Do not apply to this app.** Destinations and ordered rules are better as lists than equal decorative tiles.

No corresponding product feature is claimed.

### I066 Titled Sections

Supplied advice: Group related content into clearly labeled sections so users can scan and understand structure quickly.

Supplied agentic interpretation: Strong - agents should derive section boundaries from information architecture, keep labels specific, and verify heading semantics for accessibility.

**Assessment: Apply or reinforce in this refactor.** Specific section titles distinguish addition, fallback, preview and recovery.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### I067 Module Tabs

Supplied advice: Use a small set of tabs to switch among related content modules when only one needs to be visible at a time.

Supplied agentic interpretation: Conditional - agents should keep tab counts low, preserve state, support keyboard navigation, and avoid tabs when users must compare modules simultaneously.

**Assessment: Do not apply to this app.** The sidebar already organizes related pages without nested tabs.

No corresponding product feature is claimed.

### I068 Accordion

Supplied advice: Stack labeled sections that expand and collapse to reveal one or more bodies of content.

Supplied agentic interpretation: Conditional - agents should use accordions for scan-first content, preserve expanded state where useful, and ensure headings remain understandable when collapsed.

**Assessment: Adapt with limits.** One technical-details expander is sufficient; do not hide core help in accordions.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### I069 Collapsible Panels

Supplied advice: Let users hide secondary sections or tools to control density while preserving access to them.

Supplied agentic interpretation: Strong for expert/dense interfaces - agents should persist user choices carefully and avoid collapsing information that is required to understand current state.

**Assessment: Apply or reinforce in this refactor.** Secondary recovery-file detail can be expanded while essential outcomes stay visible.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### I070 Movable Panels

Supplied advice: Allow frequently used modular panels to be rearranged into a personalized workspace.

Supplied agentic interpretation: Conditional and complexity-heavy - agents should use this only for persistent expert workflows and must test layout persistence, reset, collision, accessibility, and cross-device behavior.

**Assessment: Do not apply to this app.** Movable panels would destabilize a small settings workflow.

No corresponding product feature is claimed.

### I071 Prioritize readability, accessibility, and an appropriate visual tone

Supplied advice: Choose composition, color, typography, imagery, and style to support comprehension, accessibility, and the desired feeling.

Supplied agentic interpretation: Essential - agents should combine design tokens with automated contrast/accessibility checks and visual review; aesthetic generation alone is insufficient.

**Assessment: Apply or reinforce in this refactor.** Use readable type, contrast, native controls and restrained color.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### I072 Design for the realities of mobile use

Supplied advice: Account for small and variable screens, touch, typing difficulty, motion, location, divided attention, and environmental constraints.

Supplied agentic interpretation: Essential for mobile agents - mobile-specific acceptance tests should cover touch targets, rotation/width changes, interruption, keyboard use, and limited-attention flows.

**Assessment: Do not apply to this app.** A mobile app is not part of this Windows refactor.

No corresponding product feature is claimed.

### I073 Vertical Stack

Supplied advice: On responsive mobile screens, place most content in a single vertical flow that can wrap and scroll naturally.

Supplied agentic interpretation: Strong default - agents should prefer robust vertical composition for text/forms and only depart when the content genuinely needs immersive or spatial layout.

**Assessment: Adapt with limits.** Use vertical flow for forms and wrapping action rows at supported widths.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### I074 Filmstrip

Supplied advice: Let users swipe through parallel full-screen items one at a time when browsing itself is useful.

Supplied agentic interpretation: Conditional - agents should use it for small, interesting peer sets, provide position cues, and avoid it when users need random access to a distant item.

**Assessment: Do not apply to this app.** A filmstrip would hide settings rather than help research capture.

No corresponding product feature is claimed.

### I075 Touch Tools

Supplied advice: Reveal transient controls on demand over immersive content so the content remains dominant when controls are not needed.

Supplied agentic interpretation: Strong for media/canvas experiences - agents should ensure controls are discoverable, remain long enough to use, support accessibility, and never hide critical status.

**Assessment: Do not apply to this app.** No immersive media canvas needs transient touch tools.

No corresponding product feature is claimed.

### I076 Bottom Navigation

Supplied advice: Place a small set of primary mobile destinations at the bottom where they are persistent and easy to reach.

Supplied agentic interpretation: Strong for top-level mobile navigation - agents should limit destinations, preserve labels/selection state, and test safe-area, keyboard, and one-handed reachability.

**Assessment: Do not apply to this app.** Bottom mobile navigation is inappropriate for this desktop window.

No corresponding product feature is claimed.

### I077 Collections and Cards

Supplied advice: Package related mobile information and actions into self-contained units that can be scanned, stacked, and rearranged.

Supplied agentic interpretation: Strong - agents should use cards only when each card has a coherent object/task boundary; arbitrary cardification can create noisy, fragmented interfaces.

**Assessment: Adapt with limits.** Destination summaries are coherent objects, without arbitrary cardification.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### I078 Infinite List

Supplied advice: Load additional list content continuously as the user approaches the end instead of requiring explicit pages.

Supplied agentic interpretation: Use cautiously - agents should preserve position, expose loading/end states, support accessible alternatives and deep links, and avoid infinite scrolling when users need a stable sense of scope.

**Assessment: Do not apply to this app.** Bounded settings lists do not need infinite scrolling.

No corresponding product feature is claimed.

### I079 Generous Borders

Supplied advice: Give touch targets enough surrounding space and hit area for reliable finger interaction.

Supplied agentic interpretation: Essential - agents should enforce minimum touch-target and spacing rules automatically and test actual hit areas, not just visible icon dimensions.

**Assessment: Apply or reinforce in this refactor.** Use 42-pixel Windows actions and 44-pixel popup actions with spacing.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### I080 Loading or Progress Indicators

Supplied advice: Make waits visible and distinguish indeterminate loading from measurable progress.

Supplied agentic interpretation: Essential - agents should instrument real asynchronous state, avoid fake progress, prevent duplicate submissions, and provide timeout/error/retry behavior.

**Assessment: Apply or reinforce in this refactor.** Destination checks show real checking state and disable duplicate checks.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### I081 Richly Connected Apps

Supplied advice: Use appropriate device capabilities and links to other apps so users do not manually transfer information between contexts.

Supplied agentic interpretation: Strong but permission-sensitive - agents should integrate camera, maps, contacts, calendar, sharing, and deep links through least-privilege APIs with clear consent and fallback paths.

**Assessment: Agree and preserve existing behavior.** The existing local browser bridge integrates capture without new device permissions.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### I082 Make It Mobile

Supplied advice: Treat mobile as a primary context with its own microinteractions, constraints, and quality bar rather than a shrunken afterthought.

Supplied agentic interpretation: Essential for mobile products - autonomous agents should run mobile-specific design, performance, accessibility, and interruption tests instead of merely applying responsive CSS.

**Assessment: Do not apply to this app.** Do not add a mobile platform merely because the book contains mobile patterns.

No corresponding product feature is claimed.

### I083 Two-Panel Selector or Split View

Supplied advice: Show a collection and the selected item's details side by side when users repeatedly move between items.

Supplied agentic interpretation: Strong on sufficiently large screens - agents should preserve synchronized selection and provide a responsive single-panel fallback for narrow layouts.

**Assessment: Defer pending need or evidence.** A split view needs evidence that repeated detail comparison is worthwhile.

No corresponding product feature is claimed.

### I084 One-Window Drilldown

Supplied advice: Navigate from a list into one item's details within the same window, with a clear path back.

Supplied agentic interpretation: Strong for mobile and focused flows - agents should preserve list state/scroll position so returning does not force users to reconstruct context.

**Assessment: Adapt with limits.** Edit a rule within its existing settings page instead of opening another window.

Implementation or retained safeguard: [SettingsWindow.Routing.cs](../../src/BeamKeep.App/SettingsWindow.Routing.cs), [RoutingEngine.cs](../../src/BeamKeep.Core/RoutingEngine.cs).

### I085 List Inlay

Supplied advice: Expand selected item details directly inside the list rather than navigating away.

Supplied agentic interpretation: Conditional - agents should use it when details are short and comparison remains useful; excessive expansion can destabilize position and scanning.

**Assessment: Apply or reinforce in this refactor.** Rule editing expands beside the rule whose values it changes.

Implementation or retained safeguard: [SettingsWindow.Routing.cs](../../src/BeamKeep.App/SettingsWindow.Routing.cs), [RoutingEngine.cs](../../src/BeamKeep.Core/RoutingEngine.cs).

### I086 Cards

Supplied advice: Represent list items as visually bounded objects that combine summary information and relevant actions.

Supplied agentic interpretation: Strong when objects have rich heterogeneous metadata - agents should keep card anatomy consistent and avoid turning every list into oversized decorative tiles.

**Assessment: Apply or reinforce in this refactor.** Each destination summary contains its mode, path and scoped actions.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### I087 Thumbnail Grid

Supplied advice: Use image-dominant grids for collections where visual recognition is more effective than textual labels.

Supplied agentic interpretation: Strong for visual assets - agents should provide meaningful alt text, lazy loading, selection states, and enough metadata for ambiguous thumbnails.

**Assessment: Do not apply to this app.** Textual destinations do not need image thumbnails.

No corresponding product feature is claimed.

### I088 Carousel

Supplied advice: Expose a horizontally navigable sequence when a small set of peer items benefits from visual browsing.

Supplied agentic interpretation: Use cautiously - agents should not hide critical content in carousels, must provide accessible controls and position cues, and should validate that swipe/keyboard behavior is discoverable.

**Assessment: Do not apply to this app.** A carousel would hide important configuration.

No corresponding product feature is claimed.

### I089 Pagination

Supplied advice: Divide large result sets into stable pages when users benefit from bounded scope, location, or direct page access.

Supplied agentic interpretation: Strong when stable navigation matters - agents should preserve filters/sorts in URLs, handle changing data consistently, and avoid page-size choices that create unnecessary friction.

**Assessment: Defer pending need or evidence.** Pagination is unnecessary at current bounds; scale evidence could change that.

No corresponding product feature is claimed.

### I090 Jump to Item

Supplied advice: Provide direct navigation to a known item or position in a large ordered collection.

Supplied agentic interpretation: Strong - agents should add jump/search affordances when linear traversal becomes costly and ensure result matching handles aliases and partial input safely.

**Assessment: Apply or reinforce in this refactor.** Name filtering helps reach a known destination in a longer list.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### I091 Alpha/Numeric Scroller

Supplied advice: Let users jump rapidly through a long alphabetic or numeric list using an indexed control.

Supplied agentic interpretation: Conditional - agents should use this only when the ordering is stable and familiar, with accessible keyboard/search alternatives.

**Assessment: Do not apply to this app.** A special alphabet scroller adds complexity beyond name filtering.

No corresponding product feature is claimed.

### I092 New-Item Row

Supplied advice: Place the create-new affordance directly in a list where new items will appear.

Supplied agentic interpretation: Strong for repetitive list editing - agents should make the insertion type explicit, validate inline creation, and preserve an obvious cancellation/error path.

**Assessment: Apply or reinforce in this refactor.** The add-destination form appears with the destination collection.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### I093 Button Groups

Supplied advice: Arrange related actions together and visually distinguish primary, secondary, and mutually exclusive choices.

Supplied agentic interpretation: Strong - agents should derive grouping from action semantics and danger level, with consistent order and keyboard/focus behavior across the product.

**Assessment: Apply or reinforce in this refactor.** Separate primary save actions, secondary checks and removal visually.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### I094 Hover or Pop-Up Tools

Supplied advice: Show contextual actions near an object when it is focused, hovered, or selected, instead of displaying every tool constantly.

Supplied agentic interpretation: Conditional - agents must provide touch and keyboard equivalents because hover is not universal, and should keep destructive actions from appearing too casually.

**Assessment: Do not apply to this app.** Keep actions visible and keyboard accessible rather than hover-only.

No corresponding product feature is claimed.

### I095 Action Panel

Supplied advice: Collect a set of actions into a visible panel when users need to choose among several operations on current content.

Supplied agentic interpretation: Strong for action-heavy screens - agents should scope the panel to the current selection/context and hide or disable impossible actions based on real state.

**Assessment: Apply or reinforce in this refactor.** Destination and rule actions stay scoped to their object.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### I096 Prominent "Done" Button or Assumed Next Step

Supplied advice: Make the completion or primary next action unmistakable, or advance automatically only when the next step is unambiguous and safe.

Supplied agentic interpretation: Essential - agents should identify one primary completion action per state and use automatic progression only when reversal and user intent are clear.

**Assessment: Apply or reinforce in this refactor.** Each form has one primary completion action with a concrete label.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### I097 Smart Menu Items

Supplied advice: Make action labels reflect the specific current object or operation so users can predict exactly what will happen.

Supplied agentic interpretation: Strong - agents should generate labels from live state and disable impossible actions, reducing ambiguity and accidental operations.

**Assessment: Apply or reinforce in this refactor.** The picker button changes from folder to note when the mode changes.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### I098 Preview

Supplied advice: Show the likely result before committing a consequential or hard-to-reverse action.

Supplied agentic interpretation: Essential for risky changes - autonomous agents should implement previews/diffs for destructive, bulk, formatting, publishing, or data-changing actions and verify preview/commit equivalence.

**Assessment: Apply or reinforce in this refactor.** Routing preview reports the actual matched rule without writing a note.

Implementation or retained safeguard: [SettingsWindow.Routing.cs](../../src/BeamKeep.App/SettingsWindow.Routing.cs), [RoutingEngine.cs](../../src/BeamKeep.Core/RoutingEngine.cs).

### I099 Spinners and Loading Indicators

Supplied advice: Immediately acknowledge work in progress and communicate whether the user should wait, continue, or can cancel.

Supplied agentic interpretation: Essential - agents should link indicators to real async operations, prevent stuck states, and expose error/retry/cancel paths rather than using decorative spinners.

**Assessment: Apply or reinforce in this refactor.** Checking and browser save states acknowledge real work, without fake percentages.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### I100 Cancelability

Supplied advice: Let users stop long-running or unwanted operations without corrupting state.

Supplied agentic interpretation: Essential - agentic systems should design cancellation semantics before implementation, including cleanup, idempotency, and a known post-cancel state.

**Assessment: Agree and preserve existing behavior.** Picker and chooser cancellation preserve settings and do not begin uncertain rollback.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### I101 Multilevel Undo

Supplied advice: Allow users to reverse a sequence of prior actions rather than only the most recent one.

Supplied agentic interpretation: Strong for creation/editing tools - agents should model commands/state changes reversibly and test complex undo/redo chains, persistence, and boundary conditions.

**Assessment: Apply or reinforce in this refactor.** Bounded settings undo restores snapshots without editing notes.

Implementation or retained safeguard: [ConfigurationEditor.cs](../../src/BeamKeep.Windows/ConfigurationEditor.cs), [ConfigurationStore.cs](../../src/BeamKeep.Windows/ConfigurationStore.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### I102 Command History

Supplied advice: Expose a readable history of actions so users can inspect what happened and, where useful, revisit or repeat it.

Supplied agentic interpretation: Especially valuable in agentic software - provenance and action history should be first-class, enabling users and auditors to reconstruct autonomous behavior.

**Assessment: Adapt with limits.** Keep session settings history for undo; do not persist captured-body history.

Implementation or retained safeguard: [ConfigurationEditor.cs](../../src/BeamKeep.Windows/ConfigurationEditor.cs), [ConfigurationStore.cs](../../src/BeamKeep.Windows/ConfigurationStore.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### I103 Macros

Supplied advice: Let users package a repeated sequence of actions into a reusable automated command.

Supplied agentic interpretation: Highly aligned with agentic development - agents can propose automation after observing repetition, but macro creation should show scope, parameters, permissions, and a safe dry-run path.

**Assessment: Adapt with limits.** Website rules automate one well-defined selection, without arbitrary macros.

Implementation or retained safeguard: [SettingsWindow.Routing.cs](../../src/BeamKeep.App/SettingsWindow.Routing.cs), [RoutingEngine.cs](../../src/BeamKeep.Core/RoutingEngine.cs).

### I104 Datatips

Supplied advice: Reveal exact values or metadata on demand when users point to or select a data mark.

Supplied agentic interpretation: Strong - agents should preserve a clean overview while making precise values accessible by mouse, touch, and keyboard, with formatting tied to data semantics.

**Assessment: Do not apply to this app.** There are no chart marks requiring datatips.

No corresponding product feature is claimed.

### I105 Data Spotlight

Supplied advice: Highlight the selected slice of a dense visualization and visually recede unrelated data.

Supplied agentic interpretation: Strong for dense data - agents should use focus state consistently across linked views and ensure dimming does not make context inaccessible.

**Assessment: Do not apply to this app.** There is no dense visualization requiring a data spotlight.

No corresponding product feature is claimed.

### I106 Dynamic Queries

Supplied advice: Let users filter data with direct controls and update the visualization immediately as criteria change.

Supplied agentic interpretation: Strong - agents should build deterministic query state, debounce expensive updates, expose active filters, and test that rapid interaction cannot produce stale or contradictory results.

**Assessment: Adapt with limits.** Destination-name filtering updates directly; research-data filtering is not built.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### I107 Data Brushing

Supplied advice: Synchronize selection across multiple views of the same data so relationships become visible.

Supplied agentic interpretation: Strong - agents should maintain one canonical selection model and verify bidirectional linking across charts/tables without mismatched IDs or lagging state.

**Assessment: Do not apply to this app.** Multiple chart views and linked data brushing are outside scope.

No corresponding product feature is claimed.

### I108 Multi-Y Graph

Supplied advice: Stack related graphs on a shared x-axis while keeping distinct y-scales separate enough for valid comparison.

Supplied agentic interpretation: Conditional - agents should use this only when common x-alignment is analytically meaningful and must label scales clearly to avoid implying false magnitude comparisons.

**Assessment: Do not apply to this app.** No quantitative chart requires multiple aligned y-scales.

No corresponding product feature is claimed.

### I109 Small Multiples

Supplied advice: Repeat the same compact visual encoding across subsets so users can compare patterns under a common scale and structure.

Supplied agentic interpretation: Strong - agents should standardize axes, encoding, ordering, and annotation across panels; inconsistent scales can quietly invalidate the comparison.

**Assessment: Do not apply to this app.** Destination objects need consistent summaries, not analytical small multiples.

No corresponding product feature is claimed.

### I110 Forgiving Format

Supplied advice: Accept reasonable variations in user input and normalize them instead of forcing one exact syntax.

Supplied agentic interpretation: Strong - agents should separate tolerant parsing from canonical storage, validate ambiguity, and never silently reinterpret security- or money-sensitive inputs.

**Assessment: Apply or reinforce in this refactor.** Normalize reasonable domain and HTTP(S) address entry without accepting credentials.

Implementation or retained safeguard: [SettingsWindow.Routing.cs](../../src/BeamKeep.App/SettingsWindow.Routing.cs), [RoutingEngine.cs](../../src/BeamKeep.Core/RoutingEngine.cs).

### I111 Structured Format

Supplied advice: Use explicit field structure or formatting when the input must follow a constrained, predictable representation.

Supplied agentic interpretation: Strong when constraints are real - agents should make the structure visible, validate incrementally, and avoid forcing segmentation that adds effort without preventing meaningful errors.

**Assessment: Apply or reinforce in this refactor.** Names, save modes, native targets and destination choices have distinct controls.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### I112 Fill-in-the-Blanks

Supplied advice: Embed inputs into natural-language or contextual phrases when the surrounding sentence makes required values easier to understand.

Supplied agentic interpretation: Useful - agents should choose this only when the sentence remains clear across localization, accessibility, and variable-length content.

**Assessment: Adapt with limits.** Explain website-to-destination mapping in words without awkward sentence-embedded inputs.

Implementation or retained safeguard: [SettingsWindow.Routing.cs](../../src/BeamKeep.App/SettingsWindow.Routing.cs), [RoutingEngine.cs](../../src/BeamKeep.Core/RoutingEngine.cs).

### I113 Input Hints

Supplied advice: Place short explanatory guidance near a control to clarify expected content, units, or rules.

Supplied agentic interpretation: Strong - agents should generate hints from actual validation rules and domain constraints so documentation cannot contradict the form.

**Assessment: Apply or reinforce in this refactor.** Put naming and file requirements beside the related controls.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### I114 Input Prompt

Supplied advice: Use concise in-field or adjacent prompts to show what kind of input is expected before typing begins.

Supplied agentic interpretation: Useful with caution - agents should not use placeholders as the only label; prompts must survive accessibility, focus, and value-entry states.

**Assessment: Apply or reinforce in this refactor.** Persistent labels and examples remain after typing begins.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### I115 Password Strength Meter

Supplied advice: Give immediate, understandable feedback about password quality while the user is choosing it.

Supplied agentic interpretation: Conditional - agents should rely on current security policy and preferably block known-compromised passwords; arbitrary composition scores can mislead users into weaker behavior.

**Assessment: Do not apply to this app.** There are no passwords or authentication fields.

No corresponding product feature is claimed.

### I116 Autocompletion

Supplied advice: Suggest likely valid values as users type so entry becomes faster and less error-prone without removing control.

Supplied agentic interpretation: Strong - agents should make ranking transparent enough, support keyboard/touch, handle no-match states, and treat remote suggestions as privacy-sensitive data flows.

**Assessment: Defer pending need or evidence.** Searchable dropdowns may help at higher scale, but no remote suggestions are added.

No corresponding product feature is claimed.

### I117 Drop-down Chooser

Supplied advice: Use a compact chooser to select from a known set when free text would create ambiguity or invalid values.

Supplied agentic interpretation: Conditional - agents should avoid huge or frequently searched sets in basic dropdowns and choose searchable/autocomplete controls when scale demands it.

**Assessment: Apply or reinforce in this refactor.** Use finite choosers for supported write modes and configured destinations.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### I118 List Builder

Supplied advice: Provide controls for adding, removing, and arranging a custom set of selected items.

Supplied agentic interpretation: Strong for multi-selection construction - agents should clearly separate available versus chosen items, prevent duplicates, and preserve order when order matters.

**Assessment: Apply or reinforce in this refactor.** Rules can be added, edited, paused, reordered and removed explicitly.

Implementation or retained safeguard: [SettingsWindow.Routing.cs](../../src/BeamKeep.App/SettingsWindow.Routing.cs), [RoutingEngine.cs](../../src/BeamKeep.Core/RoutingEngine.cs).

### I119 Good Defaults and Smart Prefills

Supplied advice: Preselect or prefill likely values when doing so reduces work without surprising the user.

Supplied agentic interpretation: Strong but evidence-dependent - agents should derive defaults from safe context or observed behavior, show them clearly, and never guess sensitive values or hide consequential assumptions.

**Assessment: Adapt with limits.** Create mode is a safe default; routing still requires an explicit destination choice.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### I120 Error Messages

Supplied advice: Explain what went wrong in specific, actionable language near the problem and tell the user how to recover.

Supplied agentic interpretation: Essential - agents should generate errors from actual validation/runtime states, preserve entered data, avoid blame, and test that every failure path offers a realistic next action.

**Assessment: Apply or reinforce in this refactor.** Show actionable runtime and validation errors near their cause.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### I121 Use design systems and atomic components

Supplied advice: Build interfaces from reusable, nested, consistently styled components and a shared system rather than one-off screens.

Supplied agentic interpretation: Essential for autonomous development - component contracts and design tokens reduce drift across agent runs, make reuse verifiable, and constrain generated UI variation.

**Assessment: Apply or reinforce in this refactor.** Reusable controls and shared write-mode metadata reduce cross-screen drift.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### I122 Design smart systems to assist without obscuring control

Supplied advice: Connected, anticipatory, assistive, and natural interfaces should use system intelligence to help users while preserving understandable interaction.

Supplied agentic interpretation: Strong but safety-sensitive - agents should make automation observable, reversible, and user-controllable, especially when predicting intent or acting on the user's behalf.

**Assessment: Agree and preserve existing behavior.** Automation remains explicit rules, user choice and conservative delivery.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

## Universal Principles of Design

### U001 Abbe Principle

Supplied advice: Measure things so that the measuring scale is aligned with the distance being measured.

Supplied agentic interpretation: Useful as a measurement principle: keep telemetry, tests, and interventions close to the behavior being measured so proxy error and attribution drift stay low.

**Assessment: Adapt with limits.** Measure actual writes and rendered UI instead of treating code or screenshots as universal proxies.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U002 Accessibility

Supplied advice: Things should be designed to be usable, without modification, by as many people as possible.

Supplied agentic interpretation: Core requirement. Agents should treat accessibility as a default acceptance criterion and test it continuously rather than bolt it on at the end.

**Assessment: Apply or reinforce in this refactor.** Add persistent labels, native keyboard operation, focus cues and high-contrast-aware colors.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U003 Ackoff’s Law

Supplied advice: It is better to do the right things wrong than the wrong things right.

Supplied agentic interpretation: Essential for autonomous work: optimize the objective before optimizing execution. A fast agent pursuing the wrong goal only fails more efficiently.

**Assessment: Apply or reinforce in this refactor.** The target remains passages in notes, so orient screens around that outcome.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U004 Aesthetic-Usability Effect

Supplied advice: Aesthetic things are perceived to be easier to use than ugly things.

Supplied agentic interpretation: Relevant to generated UI, but aesthetics must not substitute for task success. Pair visual-quality checks with usability and accessibility evidence.

**Assessment: Adapt with limits.** Polish appearance while separately validating task and filesystem behavior.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U005 Affordance

Supplied advice: The physical characteristics of a thing that influence its function and use.

Supplied agentic interpretation: Critical for agent-generated interfaces: controls should visually and behaviorally suggest valid actions while discouraging invalid ones.

**Assessment: Apply or reinforce in this refactor.** Concrete button labels and disabled incomplete actions reveal valid operations.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### U006 Alignment

Supplied advice: The arrangement of elements along a common axis based on their edges, centers, or areas.

Supplied agentic interpretation: Useful for UI generation and information layout. Agents should use alignment systematically to reduce visual noise, then verify across responsive states.

**Assessment: Apply or reinforce in this refactor.** Use aligned fields, consistent margins and a stable sidebar.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U007 Anchoring

Supplied advice: The subconscious influence of reference points on decision-making and judgment.

Supplied agentic interpretation: Important bias control. Agents should avoid letting the first estimate, architecture, or diagnosis anchor later reasoning; independent alternatives help.

**Assessment: Adapt with limits.** Review the prior UI against the supplied workflow rather than accepting its first layout.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U008 Anthropomorphism

Supplied advice: The attribution of humanlike characteristics to nonhuman things.

Supplied agentic interpretation: Conditional. Humanlike cues can improve interaction, but agents should not imply emotions, awareness, or capabilities the system does not actually possess.

**Assessment: Do not apply to this app.** Humanlike characters would imply understanding the app does not have.

No corresponding product feature is claimed.

### U009 Aposematism

Supplied advice: The use of conspicuous markings to grab attention and signal danger.

Supplied agentic interpretation: Useful for warnings and safety states. Agents can use conspicuous signals for danger, but should avoid alarm fatigue and pair visual warning with text.

**Assessment: Adapt with limits.** Reserve explicit problem styling for real failures rather than decorative danger cues.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### U010 Apparent Motion

Supplied advice: The illusion of motion created when images are displayed in rapid succession.

Supplied agentic interpretation: Useful for animation and state transitions. Agents should use apparent motion to explain change, not as decoration that obscures causality.

**Assessment: Do not apply to this app.** Animation is unnecessary for these immediate settings transitions.

No corresponding product feature is claimed.

### U011 Appeal to Nature

Supplied advice: The tendency to believe natural things are inherently better than human-created things.

Supplied agentic interpretation: Mostly a caution: agents should not assume 'natural' means safer, healthier, simpler, or better without evidence.

**Assessment: Do not apply to this app.** Naturalness is not evidence that a software design is safer or clearer.

No corresponding product feature is claimed.

### U012 Archetypes, Psychological

Supplied advice: Patterns that elicit a reflexive attentional or emotional response in humans.

Supplied agentic interpretation: Useful for rapid recognition and narrative design, but agents should treat psychological archetypes as hypotheses, not universal truths.

**Assessment: Adapt with limits.** Use familiar settings conventions without claiming universal psychological archetypes.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U013 Archetypes, System

Supplied advice: Universal structures and resulting patterns of behavior found across system types.

Supplied agentic interpretation: High value for system reasoning. Agents should look for recurring system structures and dynamics before inventing one-off fixes.

**Assessment: Adapt with limits.** Use explicit adapters and state boundaries; avoid speculative system archetype machinery.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U014 Attractiveness Bias

Supplied advice: A tendency to view attractive people as intelligent, competent, moral, and sociable.

Supplied agentic interpretation: Bias warning. Autonomous systems should not infer competence, trustworthiness, or moral value from physical attractiveness.

**Assessment: Do not apply to this app.** No people are ranked or judged by appearance.

No corresponding product feature is claimed.

### U015 Baby-Face Bias

Supplied advice: A tendency to see things with baby-faced features as having the characteristics of babies.

Supplied agentic interpretation: Bias warning. Cute or baby-like visual features can change perceived trust and vulnerability; use deliberately and never as a proxy for merit.

**Assessment: Do not apply to this app.** Cute visual cues are unnecessary and do not establish trustworthiness.

No corresponding product feature is claimed.

### U016 Back of the Dresser

Supplied advice: All parts of a design, visible and nonvisible, should be held to the same standard of quality.

Supplied agentic interpretation: Core engineering principle. Agents should apply the same quality gates to hidden code, migrations, scripts, tests, and internals as to visible UI.

**Assessment: Apply or reinforce in this refactor.** Improve hidden snapshot and persistence boundaries alongside the visible UI.

Implementation or retained safeguard: [ConfigurationEditor.cs](../../src/BeamKeep.Windows/ConfigurationEditor.cs), [ConfigurationStore.cs](../../src/BeamKeep.Windows/ConfigurationStore.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U017 Biophilia Effect

Supplied advice: A state of reduced stress and improved concentration resulting from nature views.

Supplied agentic interpretation: Useful for wellbeing-oriented environments and interfaces, but it should be applied as supportive evidence rather than a universal aesthetic rule.

**Assessment: Do not apply to this app.** Nature imagery would consume space without explaining capture.

No corresponding product feature is claimed.

### U018 Box’s Law

Supplied advice: All models are wrong, but some are useful.

Supplied agentic interpretation: Essential epistemic discipline: every model is an approximation. Agents should state assumptions, validate predictions, and switch models when evidence changes.

**Assessment: Adapt with limits.** Keep design hypotheses separate from observed functionality and usability evidence.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U019 Brooks’ Law

Supplied advice: For certain types of projects, adding people to speed things up inadvertently slows them down.

Supplied agentic interpretation: Directly applicable. Multi-agent systems should add agents only when work is decomposable and coordination cost is lower than expected benefit.

**Assessment: Adapt with limits.** Small explicit modules reduce coordination needs; no agent swarm is introduced.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U020 Brown M&M’s

Supplied advice: The use of covert, embedded tests to verify that quality standards have been met.

Supplied agentic interpretation: Excellent for autonomous QA. Embed canary checks, mutation tests, red-team probes, or seeded defects to verify that the verification system itself works.

**Assessment: Agree and preserve existing behavior.** Retain malformed-message, privacy-canary and failed-promotion checks.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U021 Bus Factor

Supplied advice: The number of team members who, if lost, would put a project in jeopardy.

Supplied agentic interpretation: Core resilience principle. Eliminate knowledge monopolies by documenting state, rotating roles, reproducing workflows, and making agent outputs independently recoverable.

**Assessment: Apply or reinforce in this refactor.** Document features, architecture, workflow and recovery so knowledge remains transferable.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### U022 Cathedral Effect

Supplied advice: High ceilings promote abstract thinking. Low ceilings promote detail-oriented thinking.

Supplied agentic interpretation: Low direct software value, but useful when physical workspace or spatial UI affects cognition. Do not generalize without contextual evidence.

**Assessment: Do not apply to this app.** Room ceiling height has no justified application to this settings window.

No corresponding product feature is claimed.

### U023 Causal Reductionism

Supplied advice: A tendency to fixate on one cause when solving problems, ignoring the reality of multiple causes.

Supplied agentic interpretation: Critical debugging principle. Agents should resist single-cause stories and test multi-factor explanations, especially for production incidents.

**Assessment: Adapt with limits.** Check validation, storage, session state and UI instead of assuming one cause.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U024 Chesterton’s Fence

Supplied advice: Seek to understand why things exist the way they do before changing or removing them.

Supplied agentic interpretation: Essential for autonomous refactoring. Before deleting legacy code, rules, or workflows, agents should determine why they exist and what failure they prevent.

**Assessment: Agree and preserve existing behavior.** Preserve existing retry, managed-content and containment safeguards after reviewing their purpose.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### U025 Clarke’s Laws

Supplied advice: Three maxims that offer insights into the nature of innovation.

Supplied agentic interpretation: Useful mindset for innovation. Agents should distinguish physical impossibility, current technical limits, and mere convention before ruling ideas out.

**Assessment: Adapt with limits.** Distinguish supported local capture from future network and sync work.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### U026 Classical Conditioning

Supplied advice: A method of influencing how a person viscerally responds to a thing.

Supplied agentic interpretation: Powerful but ethically sensitive. Agents may use associative learning for onboarding or safety, but not to manipulate users covertly.

**Assessment: Do not apply to this app.** Do not covertly condition users through rewards or alarming associations.

No corresponding product feature is claimed.

### U027 Closure

Supplied advice: The brain automatically completes recognizable forms when they are interrupted or incomplete.

Supplied agentic interpretation: Useful for visual and interaction design: agents can rely on perceptual closure to simplify forms, but must ensure missing structure does not reduce clarity.

**Assessment: Adapt with limits.** Use simple complete sections; perceptual closure is not a reason to hide controls.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U028 Cognitive Dissonance

Supplied advice: A state of mental discomfort due to incompatible attitudes, thoughts, and beliefs.

Supplied agentic interpretation: Useful signal during design changes. If user behavior conflicts with stated beliefs, agents should investigate the tension rather than exploit it.

**Assessment: Do not apply to this app.** Do not exploit inconsistency between a user's beliefs and behavior.

No corresponding product feature is claimed.

### U029 Color Effects

Supplied advice: The cognitive and behavioral effects triggered by exposure to colors.

Supplied agentic interpretation: Conditional. Agents can account for documented color effects, but should prioritize accessibility, culture, context, and empirical testing over color folklore.

**Assessment: Adapt with limits.** Color carries consistent state and hierarchy, without color-psychology claims.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U030 Color Theory

Supplied advice: A body of practical knowledge regarding the application and mixing of colors.

Supplied agentic interpretation: Core visual-system knowledge. Agents should apply color relationships consistently and validate contrast, semantics, dark mode, and cross-device rendering.

**Assessment: Apply or reinforce in this refactor.** Apply a restrained palette and verify legibility and high-contrast behavior.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U031 Common Fate

Supplied advice: The brain automatically assumes elements moving in similar ways are related.

Supplied agentic interpretation: Useful for motion design. Elements that move together will be perceived as related, so agents should ensure animated grouping reflects actual system relationships.

**Assessment: Do not apply to this app.** No coordinated animation is required for semantic grouping.

No corresponding product feature is claimed.

### U032 Comparison

Supplied advice: A method of highlighting relationships by depicting information in controlled ways.

Supplied agentic interpretation: High value for analytics and UI. Agents should compare alternatives using controlled scales and baselines so differences are meaningful rather than misleading.

**Assessment: Apply or reinforce in this refactor.** Describe save modes in comparable terms: target, grouping and edit behavior.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### U033 Confirmation

Supplied advice: A technique for preventing errors by requiring verification before actions are performed.

Supplied agentic interpretation: Core safety control for consequential actions. Agents should require confirmation when errors are costly, while avoiding unnecessary modal friction.

**Assessment: Agree and preserve existing behavior.** Native removal confirmation explains consequences and defaults to cancellation.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### U034 Confirmation Bias

Supplied advice: A tendency to favor information that confirms pre-existing views.

Supplied agentic interpretation: Essential anti-bias rule. Agents should actively seek disconfirming evidence and use independent reviewers for high-stakes conclusions.

**Assessment: Adapt with limits.** Check failure scenarios and actual artifacts rather than only successful examples.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U035 Consistency

Supplied advice: Usability and learnability improve when similar things have similar meanings and functions.

Supplied agentic interpretation: Fundamental. Generated interfaces, APIs, naming, and workflows should preserve consistent meaning unless a deliberate exception is justified and tested.

**Assessment: Apply or reinforce in this refactor.** Shared components and labels preserve the meaning of repeated controls.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U036 Constraint

Supplied advice: Limiting the actions that can be performed to simplify use and prevent error.

Supplied agentic interpretation: High value. Agents should constrain invalid states and impossible actions at the interface and type/system level instead of relying on users or later validation.

**Assessment: Apply or reinforce in this refactor.** Constrain modes, targets and incomplete submissions before saving.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### U037 Contour Bias

Supplied advice: A tendency to favor things with contoured features over angular or rectilinear features.

Supplied agentic interpretation: Mostly aesthetic and contextual. Rounded forms may feel safer or friendlier, but agents should not let this preference override function or accessibility.

**Assessment: Adapt with limits.** Modest corner rounding is a visual choice, not evidence of safer behavior.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U038 Control

Supplied advice: The level of user control should be related to the proficiency and experience of the user.

Supplied agentic interpretation: Important for adaptive systems. Agents should match control depth to user expertise and provide safe defaults without removing expert capability.

**Assessment: Apply or reinforce in this refactor.** Keep simple actions visible and advanced recovery details discoverable.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### U039 Convergence

Supplied advice: A tendency for similar characteristics to evolve independently in similar environments.

Supplied agentic interpretation: Useful for abstraction and design-system discovery: when independent solutions converge on similar forms, agents should investigate the shared constraints causing it.

**Assessment: Adapt with limits.** Share genuinely repeated control and mode knowledge without generic frameworks.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U040 Conway’s Law

Supplied advice: The structure of an organization is expressed in the design of the things it produces.

Supplied agentic interpretation: Critical for multi-agent architecture. The organization of agents and teams will leak into system structure, so boundaries should be designed intentionally.

**Assessment: Adapt with limits.** Choose module boundaries from app responsibilities rather than team topology.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U041 Cost-Benefit

Supplied advice: Value is a function of the costs of acquisition and use versus the benefits provided.

Supplied agentic interpretation: Core prioritization rule. Agents should evaluate total user and maintenance cost against expected benefit before adding features or complexity.

**Assessment: Adapt with limits.** Prioritize clearer capture setup over expensive unrelated features.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U042 Creator Blindness

Supplied advice: The inability of a creator to see fundamental flaws in their creation.

Supplied agentic interpretation: Essential. The creator agent should never be the sole reviewer; independent testing and fresh-context critique are needed to expose blind spots.

**Assessment: Adapt with limits.** Use fresh runtime inspection and regression checks; no independent user study is claimed.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U043 Crowd Intelligence

Supplied advice: An emergent intelligence arising from the unwitting collaboration of many people.

Supplied agentic interpretation: Useful when aggregating many independent judgments. Agents should preserve independence before synthesis; otherwise crowd intelligence collapses into correlated error.

**Assessment: Do not apply to this app.** Crowd aggregation is unnecessary without independent audience evidence.

No corresponding product feature is claimed.

### U044 Death Spiral

Supplied advice: A phenomenon in which a social organization persists in behaviors that lead to self-destruction.

Supplied agentic interpretation: High-value warning for organizations and autonomous loops. Detect reinforcing processes that worsen outcomes and insert stop conditions before failure accelerates.

**Assessment: Agree and preserve existing behavior.** Prevent uncertain writes from entering automatic retry loops.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### U045 Defensible Space

Supplied advice: An environment designed to signal ownership and deter crime.

Supplied agentic interpretation: Conditional for physical/security design. The general lesson is to make ownership, boundaries, and permitted access legible rather than relying on hidden rules.

**Assessment: Adapt with limits.** Make the authorized vault and target legible; physical crime prevention is out of scope.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### U046 Depth of Processing

Supplied advice: Thinking hard about a thing improves the likelihood that it can be recalled.

Supplied agentic interpretation: Useful for learning, onboarding, and documentation. Agents should encourage meaningful processing rather than flooding users with passive information.

**Assessment: Adapt with limits.** Explain causes through an example and feature map rather than a wall of instructions.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### U047 Design by Committee

Supplied advice: A design process based on consensus building, group decision-making, and extensive iteration.

Supplied agentic interpretation: Strong warning. Multi-agent consensus can dilute accountability and produce mediocre compromise; assign decision ownership and evaluate proposals against explicit criteria.

**Assessment: Adapt with limits.** One coherent control system is preferable to averaging unrelated visual proposals.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U048 Desire Line

Supplied advice: Traces of use or wear that indicate preferred methods of interaction.

Supplied agentic interpretation: Excellent evidence source. Agents should inspect actual usage paths, telemetry, workarounds, and user behavior rather than assuming intended workflows are preferred.

**Assessment: Apply or reinforce in this refactor.** Honor the supplied X/Y research workflow rather than forcing one website per note.

Implementation or retained safeguard: [SettingsWindow.Routing.cs](../../src/BeamKeep.App/SettingsWindow.Routing.cs), [RoutingEngine.cs](../../src/BeamKeep.Core/RoutingEngine.cs).

### U049 Development Cycle

Supplied advice: The stages of product creation: requirements, design, development, and testing.

Supplied agentic interpretation: Core process model. Autonomous development should maintain traceability across requirements, design, implementation, and testing while allowing iteration between stages.

**Assessment: Apply or reinforce in this refactor.** Trace recommendations to changes, tests, runtime inspection and documentation.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U050 Diffusion of Innovations

Supplied advice: A theory describing how new things gain acceptance in a population over time.

Supplied agentic interpretation: Useful for rollout strategy. Agents should adapt onboarding, support, and migration tactics to innovators, early adopters, and mainstream users rather than assume uniform adoption.

**Assessment: Defer pending need or evidence.** Broad rollout strategy requires release and audience evidence beyond this developer build.

No corresponding product feature is claimed.

### U051 Don’t Eat the Daisies

Supplied advice: The fallacy that exhaustive requirements and specification documents lead to better design.

Supplied agentic interpretation: Strong warning against over-specification. Agents should seek the minimum information needed to act, prototype, and learn instead of producing exhaustive plans before evidence exists.

**Assessment: Adapt with limits.** Use the existing functional constraints and runnable slices instead of speculative specifications.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U052 Dunbar’s Number

Supplied advice: The maximum number of relationships a person can comfortably maintain.

Supplied agentic interpretation: Relevant to team and community design. Agents should avoid coordination structures that require humans to maintain unrealistically large relationship networks.

**Assessment: Do not apply to this app.** Human relationship-network limits do not determine settings architecture.

No corresponding product feature is claimed.

### U053 Dunning-Kruger Effect

Supplied advice: A tendency for unskilled people to overestimate their competence and performance.

Supplied agentic interpretation: Essential calibration principle. Agents should expose uncertainty and validate competence with tests rather than equating fluent output with expertise.

**Assessment: Adapt with limits.** State verification limits; successful compilation does not prove usability or sync.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U054 Entry Point

Supplied advice: A point of physical or attentional entry that sets the emotional tone for subsequent interactions.

Supplied agentic interpretation: Important for first-use experience. Agents should make entry points obvious, low-friction, and representative of the product's value and safety expectations.

**Assessment: Apply or reinforce in this refactor.** Make the first destination the clear overview entry point.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U055 Error, Design

Supplied advice: A design-caused action or inaction that yields an unintended or undesirable result.

Supplied agentic interpretation: Core root-cause category. Agents should distinguish failures created by the design from user mistakes and fix the system when the design induces predictable error.

**Assessment: Apply or reinforce in this refactor.** Prevent blank-name submissions and reveal target differences before selection.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### U056 Error, Human

Supplied advice: An action, or omission of action, that leads to an unintended result.

Supplied agentic interpretation: Core human-factors principle. Treat user error as expected input to system design, not as an excuse to stop investigating.

**Assessment: Apply or reinforce in this refactor.** Treat mistakes as expected and provide specific correction without blame.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### U057 Expectation Effects

Supplied advice: Changes in perception or behavior resulting from personal expectations or expectations of others.

Supplied agentic interpretation: Important research caution. Agents should separate expectation-driven perception from measured behavior and avoid leading users or evaluators.

**Assessment: Adapt with limits.** Avoid claiming user satisfaction from a developer's favorable impression.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U058 Exposure Effect

Supplied advice: The more people are exposed to a thing, the more they like and trust it.

Supplied agentic interpretation: Useful but ethically sensitive. Repetition builds familiarity and trust, but autonomous systems should not manufacture exposure merely to manipulate preference.

**Assessment: Do not apply to this app.** Repeated prompts and exposure should not manufacture trust.

No corresponding product feature is claimed.

### U059 Face Detection

Supplied advice: The tendency to find or see human faces in objects and patterns.

Supplied agentic interpretation: Useful for attention and iconography, but agents should avoid accidental face-like patterns when they distract from intended meaning.

**Assessment: Do not apply to this app.** Faces do not help identify local note destinations.

No corresponding product feature is claimed.

### U060 Face-ism Ratio

Supplied advice: The ratio of face to body in an image that influences how the person is perceived.

Supplied agentic interpretation: Low direct engineering value and high bias risk. Do not use face-versus-body framing to infer competence or worth; only apply when explicitly relevant to visual communication research.

**Assessment: Do not apply to this app.** Face framing is unrelated to this utility and must not imply competence.

No corresponding product feature is claimed.

### U061 Factor of Safety

Supplied advice: The design of a system beyond expected loads to offset unknowns and prevent failure.

Supplied agentic interpretation: Core reliability rule. Agents should include safety margins for uncertain loads, traffic, memory, rate limits, and failure conditions rather than design at nominal capacity.

**Assessment: Agree and preserve existing behavior.** Keep bounded captures, note sizes and native responses as explicit safeguards.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### U062 Faith Follows Function

Supplied advice: Ideological and spiritual considerations should be secondary to functional considerations.

Supplied agentic interpretation: Useful as a functional-priority reminder: product ideology or style should not undermine basic usability, reliability, or user goals.

**Assessment: Adapt with limits.** Product style and ideology remain subordinate to reliable note capture.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U063 Feature Creep

Supplied advice: A continuous expansion or addition of new product features beyond the original scope.

Supplied agentic interpretation: Critical scope-control rule. Agents should require explicit value and acceptance criteria for new features and resist opportunistic additions during implementation.

**Assessment: Agree and preserve existing behavior.** Do not add cloud, social or AI features merely because the advice mentions them.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### U064 Feedback

Supplied advice: Information about status or performance used for confirmation, decision-making, and improvement.

Supplied agentic interpretation: Fundamental. Every autonomous action that affects state should produce timely, interpretable feedback for users and downstream agents.

**Assessment: Apply or reinforce in this refactor.** Actions report progress, completion, rejection and uncertainty plainly.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### U065 Feedback Loop

Supplied advice: A cycle in which output feeds back into a system as input, changing subsequent output.

Supplied agentic interpretation: Core control-system principle. Agents should monitor outputs, feed verified results back into planning, and guard against unstable or self-reinforcing loops.

**Assessment: Apply or reinforce in this refactor.** Feed build, test and screenshot evidence into the next change.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U066 Fibonacci Sequence

Supplied advice: A sequence of numbers that forms patterns commonly found in nature.

Supplied agentic interpretation: Mostly a composition heuristic, not an engineering rule. Agents may use Fibonacci relationships as an aesthetic option but should not treat them as inherently superior.

**Assessment: Do not apply to this app.** A number sequence does not justify this app's spacing or proportions.

No corresponding product feature is claimed.

### U067 Figure-Ground

Supplied advice: The brain automatically makes elements objects of focus or background.

Supplied agentic interpretation: Important visual hierarchy principle. Agents should ensure foreground/background separation is unambiguous across themes, contrast levels, and accessibility modes.

**Assessment: Apply or reinforce in this refactor.** Distinguish the task surface, secondary navigation and status area clearly.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U068 First Principles

Supplied advice: Things we know for certain to be true and that are not derived from anything else.

Supplied agentic interpretation: High value for reasoning under novelty. Agents should reduce problems to validated constraints and facts before importing conventional solutions.

**Assessment: Agree and preserve existing behavior.** Start from explicit local files, selected text and authorized routing rather than assumed syncing.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### U069 Fitts’ Law

Supplied advice: The time required to touch a target is a function of the target size and the distance to the target.

Supplied agentic interpretation: Core interaction rule. Agents should size and place controls based on target size, distance, device, and motor accessibility.

**Assessment: Apply or reinforce in this refactor.** Provide comfortably sized actions with space between them.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U070 Five Hat Racks

Supplied advice: A metaphor representing the five ways information can be organized.

Supplied agentic interpretation: Useful for information architecture. Agents should organize content by a coherent scheme—location, alphabet, time, category, or hierarchy—rather than mix schemes arbitrarily.

**Assessment: Apply or reinforce in this refactor.** Organize settings by task category, rules by priority and destinations by name.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U071 Five Tenets of Queuing

Supplied advice: Five principles for improving the experience of waiting in lines.

Supplied agentic interpretation: Useful for queues, loading, and support flows. Agents should make waiting fair, understandable, and informative, while reducing actual delay where possible.

**Assessment: Adapt with limits.** Show real checking state; no queue position or percentage is invented.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### U072 Flexibility Tradeoffs

Supplied advice: As the flexibility of a design increases, the performance of the design decreases.

Supplied agentic interpretation: Important architectural trade-off. Agents should not maximize flexibility by default; added configurability creates complexity, testing cost, and weaker optimization.

**Assessment: Adapt with limits.** Keep extension points narrow rather than adding unlimited customization.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U073 Flow

Supplied advice: A state of immersion so intense that awareness of the real world is lost.

Supplied agentic interpretation: Valuable outcome for tools and workflows. Agents should remove interruptions and keep challenge aligned with skill, but should not optimize for compulsive engagement.

**Assessment: Agree and preserve existing behavior.** Captures retain research-page focus without an automatic window switch.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### U074 Forgiveness

Supplied advice: Designs should help people avoid errors and protect them from harm when they do occur.

Supplied agentic interpretation: Fundamental resilience rule. Make actions reversible, preserve work, support undo/rollback, and design recovery paths before autonomous changes are executed.

**Assessment: Apply or reinforce in this refactor.** Offer bounded settings undo and preserve data on rejected changes.

Implementation or retained safeguard: [ConfigurationEditor.cs](../../src/BeamKeep.Windows/ConfigurationEditor.cs), [ConfigurationStore.cs](../../src/BeamKeep.Windows/ConfigurationStore.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U075 Form Follows Function

Supplied advice: Aesthetic considerations should be secondary to functional considerations.

Supplied agentic interpretation: Good default: function should constrain form. Agents can optimize aesthetics only after the interaction and information needs are satisfied.

**Assessment: Apply or reinforce in this refactor.** Use visual hierarchy to support the research task rather than compete with it.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U076 Framing

Supplied advice: A method of presenting choices in specific ways to influence decision-making and judgment.

Supplied agentic interpretation: Powerful and ethically sensitive. Agents should use framing to clarify trade-offs, not to manipulate choices by selectively presenting equivalent information.

**Assessment: Adapt with limits.** Describe save-mode tradeoffs truthfully without nudging toward hidden behavior.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### U077 Freeze-Flight-Fight-Forfeit

Supplied advice: The ordered, instinctive response to acute stress.

Supplied agentic interpretation: Important for high-stress systems. Agents should assume cognition degrades under threat and simplify critical actions, warnings, and recovery accordingly.

**Assessment: Adapt with limits.** Use concrete recovery actions without treating this as an emergency-control system.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### U078 Gall’s Law

Supplied advice: All successful complex things begin as simple things and become complex through iteration.

Supplied agentic interpretation: Core architecture principle. Start with a small working system and evolve it through validated increments rather than designing untested complexity up front.

**Assessment: Agree and preserve existing behavior.** Evolve the already working capture pipeline rather than replacing it wholesale.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### U079 Gamification

Supplied advice: Using gaming strategies in nongame contexts to enhance experience and modify behavior.

Supplied agentic interpretation: Conditional. Game mechanics can improve learning and motivation, but agents should avoid dark-pattern engagement loops or rewards disconnected from user goals.

**Assessment: Do not apply to this app.** Streaks, points and rewards would add distraction to note taking.

No corresponding product feature is claimed.

### U080 Garbage In–Garbage Out

Supplied advice: The quality of system output is largely dependent on the quality of system input.

Supplied agentic interpretation: Fundamental data rule. Agents should validate input quality, provenance, schemas, and assumptions before trusting generated analyses or downstream outputs.

**Assessment: Agree and preserve existing behavior.** Keep strict payload, configuration, path and encoding validation.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### U081 Gates’ Rule of Automation

Supplied advice: Automation applied to an operation will magnify both its efficiencies and deficiencies.

Supplied agentic interpretation: Essential automation warning. Agents should fix broken processes before automating them because autonomy magnifies both good and bad workflow design.

**Assessment: Agree and preserve existing behavior.** Rules automate a validated explicit transfer; unsafe capture remains refused.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### U082 Gloss Bias

Supplied advice: A preference for glossy versus dull objects

Supplied agentic interpretation: Low direct software relevance. Gloss can influence perceived quality, but agents should prefer readability, glare control, and context over superficial shine.

**Assessment: Do not apply to this app.** Glossy surfaces do not improve legibility or task understanding.

No corresponding product feature is claimed.

### U083 Golden Ratio

Supplied advice: A ratio within the elements of a form, such as height to width, approximating 0.618.

Supplied agentic interpretation: Optional aesthetic heuristic only. Agents should never use the golden ratio as a substitute for tested hierarchy, spacing, or composition.

**Assessment: Do not apply to this app.** The golden ratio is not a requirement for usable controls.

No corresponding product feature is claimed.

### U084 Good Continuation

Supplied advice: The brain automatically assumes elements in motion continue in their established directions.

Supplied agentic interpretation: Useful for layout and motion. Agents should preserve smooth continuation when it reflects real relationships, and break it deliberately when attention must shift.

**Assessment: Adapt with limits.** Use consistent vertical flow to communicate sequence, without unnecessary motion.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U085 Groupthink

Supplied advice: A decision-making phenomenon that occurs when group harmony is overprioritized.

Supplied agentic interpretation: Critical for multi-agent systems. Independent proposal generation, dissent roles, and blind evaluation should prevent harmony from replacing evidence.

**Assessment: Adapt with limits.** Test assumptions and failures rather than accepting agreement as evidence.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U086 Gutenberg Diagram

Supplied advice: A diagram that describes the pattern followed by the eyes when looking at a page of information.

Supplied agentic interpretation: Useful for page scanning patterns, but contextual. Agents should test reading paths for the actual language, device, and layout rather than apply the diagram mechanically.

**Assessment: Adapt with limits.** Use natural top-to-bottom reading order; do not enforce a universal scanning diagram.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U087 Habituation

Supplied advice: Repeated exposure to a stimulus reduces the response to that stimulus.

Supplied agentic interpretation: Important for alerts and recurring UI. Agents should detect habituation and vary or escalate critical signals so users do not become blind to them.

**Assessment: Apply or reinforce in this refactor.** Keep ordinary guidance quiet and avoid repeated warning walls.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### U088 Hanlon’s Razor

Supplied advice: Never attribute to malice what can be adequately explained by incompetence.

Supplied agentic interpretation: Useful debugging prior. Assume mistakes, ambiguity, or missing context before malicious intent unless evidence supports adversarial behavior.

**Assessment: Apply or reinforce in this refactor.** Describe the observed problem and fix without assigning motives or blame.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### U089 Hick’s Law

Supplied advice: Time to make a decision increases as the number of decision options increases.

Supplied agentic interpretation: Core decision-design rule. Agents should reduce, group, or stage options when choice complexity slows users, while preserving necessary distinctions.

**Assessment: Apply or reinforce in this refactor.** Offer three distinct modes and reveal only the selected mode's requirements.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### U090 Hierarchy of Needs

Supplied advice: A hierarchy of user-centered goals that a design must satisfy to achieve optimal success.

Supplied agentic interpretation: Useful prioritization model. Agents should satisfy basic functionality, reliability, and usability before optimizing higher-order delight or personalization.

**Assessment: Apply or reinforce in this refactor.** Prioritize functionality, reliable writes and clarity before decorative delight.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U091 Highlighting

Supplied advice: A technique for focusing attention on an area of text or image.

Supplied agentic interpretation: Useful attention control. Agents should highlight only genuinely important content and maintain an emphasis budget so salience remains meaningful.

**Assessment: Apply or reinforce in this refactor.** Use accent color for the selected page and primary action sparingly.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U092 Horror Vacui

Supplied advice: A tendency to fill blank spaces with things rather than leaving spaces empty.

Supplied agentic interpretation: Strong warning against clutter. Agents should preserve whitespace and resist filling every empty region with controls, content, or generated suggestions.

**Assessment: Apply or reinforce in this refactor.** Leave breathing room instead of filling every region with generated content.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U093 Icarus Matrix

Supplied advice: A 2×2 matrix representing the possible success-failure outcomes of a design iteration.

Supplied agentic interpretation: Useful for experimentation governance. Agents should classify iterations by both outcome and learning value, not just success/failure of the immediate artifact.

**Assessment: Adapt with limits.** Record what each experiment establishes and what remains untested.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U094 Iconic Representation

Supplied advice: The use of pictorial images to improve recognition and recall.

Supplied agentic interpretation: Core UI principle. Use familiar icons when recognition is reliable, but pair ambiguous or critical icons with text labels.

**Assessment: Adapt with limits.** Text labels are sufficient; ambiguous icon-only actions are avoided.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U095 Identifiable Victim Effect

Supplied advice: A single, identifiable victim elicits more helping behaviors than a group of anonymous victims.

Supplied agentic interpretation: Ethically sensitive. Concrete stories can motivate action, but agents should not let one vivid case outweigh population-level evidence.

**Assessment: Do not apply to this app.** A vivid research example must not replace evidence about all users.

No corresponding product feature is claimed.

### U096 IKEA Effect

Supplied advice: The act of creating a thing increases the perceived value of that thing to the creator.

Supplied agentic interpretation: Useful for customization and creation tools. User effort can increase attachment, but agents should not create pointless work merely to manufacture commitment.

**Assessment: Adapt with limits.** Meaningful naming supports ownership without requiring needless effort.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### U097 Inattentional Blindness

Supplied advice: A failure to perceive an unexpected stimulus presented in clear view.

Supplied agentic interpretation: Important attention limit. Agents should not assume visible equals noticed; critical information needs timing, salience, and verification.

**Assessment: Apply or reinforce in this refactor.** Keep the result visible near its action, not merely present somewhere on screen.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### U098 Interference Effects

Supplied advice: Things that trigger conflicting thought processes, reducing reaction and thinking efficiency.

Supplied agentic interpretation: Core usability concern. Remove conflicting signals, mappings, shortcuts, and messages that force incompatible responses.

**Assessment: Apply or reinforce in this refactor.** Use consistent semantics and retain the existing browser shortcut.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U099 Inverted Pyramid

Supplied advice: The presentation of information from most important to least important.

Supplied agentic interpretation: Strong communication rule. Agents should put the most important information first, then details and background, especially in alerts, reports, and summaries.

**Assessment: Apply or reinforce in this refactor.** Lead help and the guide with workflow and outcomes before technical constraints.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### U100 Iron Triangle

Supplied advice: A model that proposes three constraints for all projects: time, cost, and scope.

Supplied agentic interpretation: Essential project trade-off model. Autonomous planning should make time, cost/resource, and scope tensions explicit rather than pretending all can be maximized.

**Assessment: Adapt with limits.** Keep this refactor bounded; no precise delivery-cost claim is fabricated.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U101 Iteration

Supplied advice: Designing things in phases, each phase building on the last, until a desired result is achieved.

Supplied agentic interpretation: Core autonomous-development loop. Make small changes, test, learn, and revise instead of treating the first plan as final.

**Assessment: Apply or reinforce in this refactor.** Build, inspect, correct and verify the runnable UI incrementally.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U102 Kano Model

Supplied advice: A model for understanding customer needs and then prioritizing design features accordingly.

Supplied agentic interpretation: High value for product prioritization. Agents should distinguish basic expectations, performance features, and delight features before allocating effort.

**Assessment: Adapt with limits.** Fix basic clarity and reliability before optional delight features.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U103 KISS

Supplied advice: Simple designs work better and are more reliable than complex designs.

Supplied agentic interpretation: Core. Prefer the simplest design that satisfies requirements and evidence; unnecessary complexity creates more failure modes for agents and humans.

**Assessment: Apply or reinforce in this refactor.** Retain WPF and a small shared control layer instead of adding a large framework.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U104 Knowing-Doing Gap

Supplied advice: The divide that exists between knowing how to do something and actually doing it.

Supplied agentic interpretation: Important operational lesson. Agents should convert knowledge into executable checklists, policies, tests, and scheduled actions rather than merely documenting lessons.

**Assessment: Apply or reinforce in this refactor.** Apply accepted recommendations in code and checks, not only in a report.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U105 Learnability

Supplied advice: The ease with which a new thing can be understood and productively used.

Supplied agentic interpretation: Fundamental UX requirement. Agent-generated systems should expose progressive paths from novice success to efficient expert use.

**Assessment: Apply or reinforce in this refactor.** Explain the first-use sequence and provide concrete destination examples.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U106 Left-Digit Effect

Supplied advice: People give more weight to the left-most digits of prices in buying decisions.

Supplied agentic interpretation: Mostly a pricing/behavior bias. Agents should not exploit left-digit effects deceptively; if used in commerce, pricing should remain transparent and honest.

**Assessment: Do not apply to this app.** Pricing psychology does not belong in a local developer utility.

No corresponding product feature is claimed.

### U107 Legibility

Supplied advice: The visual clarity of text, generally based on size, typeface, contrast, line length, and spacing.

Supplied agentic interpretation: Core content and UI quality. Agents should validate typography, contrast, line length, scale, and responsive behavior rather than only semantic correctness.

**Assessment: Apply or reinforce in this refactor.** Use readable fonts, adequate contrast and wrapping at supported widths.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U108 Levels of Invention

Supplied advice: A model that classifies inventions based on complexity, nonobviousness, and impact.

Supplied agentic interpretation: Useful for innovation planning. Agents should distinguish incremental improvements from deeper inventions because evidence, risk, and validation needs differ.

**Assessment: Adapt with limits.** This is an incremental improvement, not an invention claim.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U109 Leverage Point

Supplied advice: A place within a system where small changes produce big effects.

Supplied agentic interpretation: Excellent systems principle. Agents should search for high-leverage changes before applying broad rewrites or many low-impact patches.

**Assessment: Apply or reinforce in this refactor.** Shared write-mode knowledge and editor state address high-impact sources of drift.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U110 MAFA Effect

Supplied advice: The average face of a local population is more attractive than any individual face.

Supplied agentic interpretation: Low direct software value and bias-prone. Do not treat population-average facial appearance as a universal design target or infer quality from it.

**Assessment: Do not apply to this app.** Facial attractiveness is irrelevant and inappropriate as a quality criterion.

No corresponding product feature is claimed.

### U111 Magic Triangle

Supplied advice: A triangular relationship between facial features that creates the illusion of sentience.

Supplied agentic interpretation: Conditional for character/face design. Human-perception cues can imply agency; agents should use them carefully and avoid misleading anthropomorphic impressions.

**Assessment: Do not apply to this app.** The interface should not imply sentience through face-like design.

No corresponding product feature is claimed.

### U112 Maintainability

Supplied advice: The ease with which a thing can be accessed, inspected, repaired, and serviced.

Supplied agentic interpretation: Core engineering criterion. Agents should favor designs that are easy to inspect, diagnose, update, test, and repair over clever but opaque implementations.

**Assessment: Apply or reinforce in this refactor.** Separate page presentation, reusable controls and guarded editor state.

Implementation or retained safeguard: [ConfigurationEditor.cs](../../src/BeamKeep.Windows/ConfigurationEditor.cs), [ConfigurationStore.cs](../../src/BeamKeep.Windows/ConfigurationStore.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U113 Mapping

Supplied advice: A correspondence in layout and movement between controls and the things they control.

Supplied agentic interpretation: Fundamental interaction principle. Controls, data, and outcomes should have clear spatial or conceptual correspondence so users can predict effects.

**Assessment: Apply or reinforce in this refactor.** Present each website rule with its destination and explicit priority.

Implementation or retained safeguard: [SettingsWindow.Routing.cs](../../src/BeamKeep.App/SettingsWindow.Routing.cs), [RoutingEngine.cs](../../src/BeamKeep.Core/RoutingEngine.cs).

### U114 Maslow’s Hammer

Supplied advice: The tendency to approach problems based on the tools and expertise at hand.

Supplied agentic interpretation: Critical anti-tool-bias rule. Agents should not force every problem into the tools or frameworks they happen to know; tool choice follows problem structure.

**Assessment: Adapt with limits.** Choose native WPF reuse because it fits this repository, not from tool fashion.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U115 MAYA

Supplied advice: A strategy for determining the most commercially viable aesthetic for a design.

Supplied agentic interpretation: Useful innovation heuristic. Agent-generated design should balance novelty with familiarity and test how far change can go before users lose comprehension or acceptance.

**Assessment: Adapt with limits.** Update the layout while preserving familiar Windows controls and capture conventions.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U116 Mental Model

Supplied advice: A mental simulation of how things work.

Supplied agentic interpretation: Core. Agents should explicitly model the user's understanding of the system and compare it with actual behavior to detect mismatches.

**Assessment: Apply or reinforce in this refactor.** Explain the causal route from selection to a local Markdown note.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### U117 Miller’s Law

Supplied advice: The number of objects an average person can hold in working memory is 7±2.

Supplied agentic interpretation: Useful only as a reminder of limited working memory, not a numeric UI law. Agents should chunk information and test comprehension instead of enforcing seven-item limits.

**Assessment: Adapt with limits.** Reduce memory burden through visible choices without enforcing a seven-item rule.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U118 Mimicry

Supplied advice: Copying properties from familiar things in order to realize benefits of those properties.

Supplied agentic interpretation: Useful for transfer learning in design. Copy familiar properties only when the underlying function and context are truly analogous.

**Assessment: Apply or reinforce in this refactor.** Native fields and pickers provide familiar behavior where the analogy is real.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U119 Minimum-Viable Product

Supplied advice: A version of a product with just enough features to evaluate customer demand.

Supplied agentic interpretation: Core product-learning strategy. Agents should build the smallest version that can test the riskiest assumptions, not the smallest version that merely looks shippable.

**Assessment: Adapt with limits.** Preserve the validated local slice instead of claiming a production MVP release.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### U120 Mnemonic Device

Supplied advice: Techniques for making things more meaningful and memorable.

Supplied agentic interpretation: Useful for onboarding and memory support. Agents should favor meaningful cues, structure, and retrieval aids over expecting users to remember arbitrary information.

**Assessment: Apply or reinforce in this refactor.** Use the concrete X/Y example and feature map as retrieval aids.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### U121 Modularity

Supplied advice: Managing system complexity by dividing large systems into smaller, self-contained systems.

Supplied agentic interpretation: Fundamental for agentic systems. Decompose software and agent workflows into bounded modules with explicit contracts, ownership, and independent testability.

**Assessment: Apply or reinforce in this refactor.** Small page modules, editor state and mode metadata have explicit responsibilities.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U122 Nirvana Fallacy

Supplied advice: The tendency to disregard good solutions because they fall short of perfection.

Supplied agentic interpretation: Essential pragmatism. Agents should compare real alternatives rather than reject workable solutions because an imagined perfect option exists.

**Assessment: Adapt with limits.** Deliver verified improvements without pretending all future qualification is complete.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U123 No Single Point of Failure

Supplied advice: The design of systems to be able to continue operating even when components fail.

Supplied agentic interpretation: Core resilience requirement. Eliminate components, credentials, services, or agents whose single failure would halt the whole system where the cost justifies redundancy.

**Assessment: Adapt with limits.** Fail safely when the host is unavailable; speculative redundant hosts are unnecessary.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### U124 Normal Distribution

Supplied advice: A bell-shaped curve formed by plotting the frequency of a variable within a population.

Supplied agentic interpretation: Useful statistical baseline, not a default assumption. Agents should test distribution shape before applying normal-model reasoning.

**Assessment: Do not apply to this app.** No statistical population is modeled and no normal distribution is assumed.

No corresponding product feature is claimed.

### U125 Not Invented Here

Supplied advice: A tendency to oppose ideas and innovations that originate outside of your social group.

Supplied agentic interpretation: Critical collaboration bias. Agents should evaluate external code and ideas on evidence, not origin, while preserving provenance and security review.

**Assessment: Apply or reinforce in this refactor.** Assess supplied advice on usefulness rather than its external origin.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U126 Nudge

Supplied advice: A method of influencing behavior without restricting options or changing incentives.

Supplied agentic interpretation: Useful but ethically constrained. Agents may nudge toward safer or easier choices when transparent and aligned with user goals, never to covertly override autonomy.

**Assessment: Adapt with limits.** Show a safe create default while keeping alternatives equally understandable.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### U127 Number-Space Associations

Supplied advice: The intuition that serial information is spatially organized by magnitude along an axis.

Supplied agentic interpretation: Useful in numeric controls and spatial layouts. Agents should match culturally expected number-direction mappings and validate for locale differences.

**Assessment: Apply or reinforce in this refactor.** Number rules from top to bottom in their actual evaluation order.

Implementation or retained safeguard: [SettingsWindow.Routing.cs](../../src/BeamKeep.App/SettingsWindow.Routing.cs), [RoutingEngine.cs](../../src/BeamKeep.Core/RoutingEngine.cs).

### U128 Ockham’s Razor

Supplied advice: Given a choice between functionally equivalent designs, the simplest design should be selected.

Supplied agentic interpretation: Core design selection rule. Between equally effective solutions, prefer the simpler one because it reduces implementation, explanation, and verification cost.

**Assessment: Apply or reinforce in this refactor.** Prefer a small component layer over an equally effective complex framework.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U129 Operant Conditioning

Supplied advice: Using rewards and punishments to change the frequency and durability of a behavior.

Supplied agentic interpretation: Powerful but risky. Agents should use reinforcement for learning or habit formation only with explicit user benefit and safeguards against addictive behavior.

**Assessment: Do not apply to this app.** No rewards or punishments are added to shape research habits.

No corresponding product feature is claimed.

### U130 Orientation Sensitivity

Supplied advice: Certain line orientations are more quickly and easily processed and discriminated than others.

Supplied agentic interpretation: Useful for visual detection and chart design. Agents should choose line orientations for discriminability and not depend on fine angular differences when accuracy matters.

**Assessment: Do not apply to this app.** Fine angular discrimination is irrelevant to text-based settings.

No corresponding product feature is claimed.

### U131 Paradox of Great Ideas

Supplied advice: Great ideas are indistinguishable from crazy ideas when first introduced.

Supplied agentic interpretation: Important innovation governance. Agents should not discard unusual ideas merely for sounding implausible; require experiments that can cheaply separate breakthrough from nonsense.

**Assessment: Adapt with limits.** Evaluate unusual suggestions through bounded experiments rather than unsupported dismissal.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U132 Paradox of Unanimity

Supplied advice: Extreme agreement in a diverse population is more likely the result of error than of consensus.

Supplied agentic interpretation: Excellent anti-consensus rule. Near-unanimous agent agreement should trigger checks for shared prompts, shared data, duplicated failure modes, or evaluation leakage.

**Assessment: Adapt with limits.** A uniform agreement score is not evidence; the ledger includes limits and refusals.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U133 Pareto Principle

Supplied advice: A small percentage of variables in any large system is responsible for most of its behaviors.

Supplied agentic interpretation: Core prioritization heuristic. Agents should identify the small set of causes, users, features, or defects driving most outcomes before optimizing the long tail.

**Assessment: Adapt with limits.** Concentrate work on destination clarity and routing rather than unmeasured feature counts.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U134 Peak-End Rule

Supplied advice: People remember and judge an experience based on its most intense moment and its end.

Supplied agentic interpretation: Important UX principle. Agents should deliberately design peak moments and endings, especially failure recovery and task completion, because they dominate memory.

**Assessment: Apply or reinforce in this refactor.** Give completion and failure recovery clear, honest endings.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### U135 Performance Load

Supplied advice: The greater the effort required to complete a task, the less likely the task will be completed.

Supplied agentic interpretation: Core friction rule. Reduce unnecessary cognitive and physical workload, but preserve deliberate effort where it prevents errors or supports informed choice.

**Assessment: Apply or reinforce in this refactor.** Remove repeated explanations and block incomplete actions before launching dialogs.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### U136 Performance vs. Preference

Supplied advice: Increasing performance does not necessarily increase desirability.

Supplied agentic interpretation: Important warning. What users say they prefer may differ from what helps them perform; agents should triangulate preference with observed outcomes.

**Assessment: Defer pending need or evidence.** Preference and performance need real user evidence beyond this development run.

No corresponding product feature is claimed.

### U137 Perspective Cues

Supplied advice: Visual properties that create the perception of depth and three-dimensionality.

Supplied agentic interpretation: Useful for spatial and visual interfaces. Agents should apply depth cues consistently and test them across screen, AR/VR, and accessibility conditions.

**Assessment: Do not apply to this app.** Three-dimensional depth is unnecessary for local capture settings.

No corresponding product feature is claimed.

### U138 Perverse Incentive

Supplied advice: An incentive that unintentionally worsens the problem it seeks to solve.

Supplied agentic interpretation: Critical incentive-design warning. Agents should simulate how metrics and rewards might be gamed or create harmful second-order behavior before deployment.

**Assessment: Do not apply to this app.** Do not optimize usage metrics in ways that encourage unnecessary captures.

No corresponding product feature is claimed.

### U139 Phonetic Symbolism

Supplied advice: The meaning conveyed by the sounds of words.

Supplied agentic interpretation: Conditional for naming and branding. Sound symbolism can influence perception, but agents should treat it as a weak heuristic and test cross-language effects.

**Assessment: Adapt with limits.** Use understandable action names; cross-language sound symbolism is not needed.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U140 Picture Superiority Effect

Supplied advice: Pictures are remembered better than words.

Supplied agentic interpretation: Useful for memory and instruction. Agents should prefer visuals when they genuinely convey structure better than text, while providing accessible alternatives.

**Assessment: Apply or reinforce in this refactor.** Provide actual screenshots and a feature map alongside textual instructions.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### U141 Play Preferences

Supplied advice: A tendency for male children and female children to like different kinds of play.

Supplied agentic interpretation: Low-confidence and socially sensitive. Agents should not stereotype users by sex or gender; use observed individual preferences and inclusive testing instead.

**Assessment: Do not apply to this app.** Do not infer interface or play preferences from sex or gender.

No corresponding product feature is claimed.

### U142 Poka-Yoke

Supplied advice: A thing designed to prevent defects and errors.

Supplied agentic interpretation: Core reliability principle. Design errors out structurally with types, constraints, safe defaults, fixtures, and interlocks instead of depending on perfect behavior.

**Assessment: Apply or reinforce in this refactor.** Constrained controls and validation prevent predictable selection and naming mistakes.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### U143 Premature Optimization

Supplied advice: Making elements of a design efficient before they are recognized as important or even needed.

Supplied agentic interpretation: Essential. Agents should measure before optimizing and delay performance work until the bottleneck is demonstrated and requirements are stable enough.

**Assessment: Agree and preserve existing behavior.** Avoid unrelated optimization of the verified filesystem path.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### U144 Priming

Supplied advice: Activating specific concepts in memory to influence subsequent thoughts and behaviors.

Supplied agentic interpretation: Powerful and ethically sensitive. Agents should use priming only to clarify context or expectations, not to covertly manipulate decisions.

**Assessment: Adapt with limits.** Contextual examples explain the task without covert persuasion.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U145 Process Eats Goal

Supplied advice: A situation in which people follow a process that undermines the greater goal.

Supplied agentic interpretation: Core governance warning. Agents should treat process as a means and periodically test whether procedures still advance the actual objective.

**Assessment: Adapt with limits.** Use the advice to improve research capture, not to add ceremonial infrastructure.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U146 Product Life Cycle

Supplied advice: The common stages of life for products.

Supplied agentic interpretation: Useful for lifecycle planning. Agents should change architecture, investment, migration, and support strategy as products move from introduction to growth, maturity, and decline.

**Assessment: Defer pending need or evidence.** Release lifecycle investment remains governed by the existing production plan.

No corresponding product feature is claimed.

### U147 Progressive Disclosure

Supplied advice: A method of managing complexity in which only necessary or requested information is displayed.

Supplied agentic interpretation: High value. Agents should reveal complexity progressively so novices see what they need while advanced capability remains discoverable.

**Assessment: Apply or reinforce in this refactor.** Show mode-specific constraints and expandable technical recovery detail.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### U148 Progressive Subtraction

Supplied advice: Reducing the number of perceptible elements in a design over time.

Supplied agentic interpretation: Useful simplification technique. Agents should remove low-value elements iteratively and validate after each subtraction rather than perform one dramatic purge.

**Assessment: Apply or reinforce in this refactor.** Remove redundant warning paragraphs from primary settings screens.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### U149 Propositional Density

Supplied advice: The number of independent meanings conveyed by a design.

Supplied agentic interpretation: Useful communication metric. Agents should maximize meaningful information per element without making individual elements ambiguous or cognitively overloaded.

**Assessment: Adapt with limits.** Each summary conveys name, mode and target without ambiguous overloaded symbols.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### U150 Prospect-Refuge

Supplied advice: A preference for environments where people can see without being seen.

Supplied agentic interpretation: Mostly spatial/environmental. In digital or immersive spaces, agents can balance overview with safe focus, but should not force the principle where it lacks evidence.

**Assessment: Do not apply to this app.** Physical prospect-refuge effects are not established for this settings window.

No corresponding product feature is claimed.

### U151 Prototyping

Supplied advice: Building low-fidelity models to explore ideas and deeply understand problems.

Supplied agentic interpretation: Core discovery tool. Agents should prototype cheaply to answer uncertain questions and clearly separate disposable experiments from production code.

**Assessment: Adapt with limits.** A runnable preview helps check this refactor without shipping a parallel mockup.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U152 Proximity

Supplied advice: The brain automatically assumes elements that are close together are related.

Supplied agentic interpretation: Fundamental grouping cue. Agents should use proximity to reflect semantic relationships and ensure spacing does not contradict component hierarchy.

**Assessment: Apply or reinforce in this refactor.** Place related labels, hints, errors and actions near each other.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U153 Readability

Supplied advice: The ease with which text can be understood, based on the complexity of words and sentences.

Supplied agentic interpretation: Core content-quality principle. Agents should adapt vocabulary and sentence complexity to the audience and test comprehension rather than optimize for sophistication.

**Assessment: Apply or reinforce in this refactor.** Use ordinary language and explain unfamiliar concepts with examples.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### U154 Reciprocity

Supplied advice: The tendency for people to give back to those who have given to them.

Supplied agentic interpretation: Ethically sensitive. Reciprocity can support healthy communities, but agents should never create artificial obligations or pressure users into engagement.

**Assessment: Do not apply to this app.** The product should not create obligations or pressure to share.

No corresponding product feature is claimed.

### U155 Recognition over Recall

Supplied advice: Memory for recognizing things is better than memory for recalling things.

Supplied agentic interpretation: Fundamental UX rule. Prefer visible choices, examples, history, and autocomplete over requiring users to remember commands or hidden state.

**Assessment: Apply or reinforce in this refactor.** Show modes and destinations so users recognize rather than remember them.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### U156 Redundancy

Supplied advice: Using backup or fail-safe elements to maintain system performance in the event of failure.

Supplied agentic interpretation: Core resilience mechanism. Use diverse backups and fail-safes where failures matter, while accounting for correlated failure and maintenance cost.

**Assessment: Agree and preserve existing behavior.** Keep previous settings snapshots and independent safeguards where they already matter.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### U157 Reverse Salient

Supplied advice: An element that limits the overall performance of the system of which it is part.

Supplied agentic interpretation: Excellent bottleneck principle. Agents should identify the component limiting overall system performance before optimizing stronger parts.

**Assessment: Adapt with limits.** The setup mental model is the observed bottleneck; no throughput claim is made.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U158 Root Cause

Supplied advice: The key initiating cause in a sequence of events that leads to an event of interest.

Supplied agentic interpretation: Core debugging discipline. Agents should trace failures to initiating causes and systemic contributors rather than stop at the first observable symptom.

**Assessment: Apply or reinforce in this refactor.** Fix underlying coupling and unclear semantics rather than simply recoloring controls.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U159 Rosetta Stone

Supplied advice: A strategy for communicating novel information using elements of common understanding.

Supplied agentic interpretation: Excellent for onboarding and novel concepts. Agents should explain unfamiliar ideas through a shared, verifiable reference point before introducing new terminology.

**Assessment: Apply or reinforce in this refactor.** Explain destinations using familiar folders, notes and a running research log.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### U160 Rule of Thirds

Supplied advice: A technique of composition in which a medium is divided into thirds.

Supplied agentic interpretation: Optional composition scaffold. Agents can use the rule of thirds to guide emphasis, but should discard it when stronger evidence or layout needs justify another structure.

**Assessment: Do not apply to this app.** Rule-of-thirds composition is unnecessary for these forms.

No corresponding product feature is claimed.

### U161 Saint-Venant’s Principle

Supplied advice: Local effects of loads on structures have negligible global effects.

Supplied agentic interpretation: Useful mainly as an analogy in software: local disturbances should be contained by clear boundaries; agents should verify when effects really remain local.

**Assessment: Adapt with limits.** Keep UI effects local to their page and persistence effects inside the editor.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U162 Satisficing

Supplied advice: A problem-solving strategy that seeks a satisfactory versus optimal solution.

Supplied agentic interpretation: Core pragmatic strategy. Agents should choose satisfactory solutions under real constraints when further optimization has lower expected value than shipping and learning.

**Assessment: Adapt with limits.** Choose a verified, understandable solution rather than endless stylistic optimization.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U163 Savanna Preference

Supplied advice: A preference for savanna-like environments over other types of environments.

Supplied agentic interpretation: Low direct software value. Nature-like imagery may improve preference in some contexts, but agentic design should validate audience and cultural fit.

**Assessment: Do not apply to this app.** Savanna imagery has no demonstrated value in a research settings window.

No corresponding product feature is claimed.

### U164 Scaling Fallacy

Supplied advice: The assumption that designs that work at one scale will work at smaller or larger scales.

Supplied agentic interpretation: Critical. Agents must retest assumptions when scaling users, data, latency, teams, or hardware because behavior rarely scales linearly.

**Assessment: Apply or reinforce in this refactor.** Check the supported minimum window size and longer destination lists separately.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U165 Scarcity

Supplied advice: Things become more desirable when they are in short supply or occur infrequently.

Supplied agentic interpretation: Ethically sensitive. Scarcity can drive action, but agents should never fabricate scarcity or urgency; use only truthful availability information.

**Assessment: Do not apply to this app.** Do not invent scarcity or urgency; chooser expiry reflects actual retained-state limits.

No corresponding product feature is claimed.

### U166 Selection Bias

Supplied advice: A bias in the way evidence is collected that distorts analysis and conclusions.

Supplied agentic interpretation: Essential research discipline. Agents should inspect sampling and missing populations before drawing conclusions or optimizing from collected data.

**Assessment: Adapt with limits.** State that synthetic scenarios do not represent every user or sync provider.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U167 Self-Similarity

Supplied advice: A property in which a thing is composed of similar patterns at multiple levels of scale.

Supplied agentic interpretation: Useful for scalable design systems. Repeating patterns across levels can improve coherence, but excessive self-similarity can hide important distinctions.

**Assessment: Apply or reinforce in this refactor.** Reuse coherent controls across pages while preserving mode distinctions.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U168 Serial Position Effects

Supplied advice: Things at the beginnings and ends of sequences are more memorable than things in the middle.

Supplied agentic interpretation: Useful communication rule. Put critical information at beginnings or endings and do not bury essential actions in the middle of long sequences.

**Assessment: Apply or reinforce in this refactor.** Keep the main task at the start and the action result easy to find.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U169 Shaping

Supplied advice: Training a target behavior by reinforcing successive approximations of that behavior.

Supplied agentic interpretation: Useful for training agents and users. Reinforce incremental progress toward complex behavior, but ensure the final objective and rationale remain explicit.

**Assessment: Adapt with limits.** First-use steps support progress without behavior-shaping rewards.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U170 Signal-to-Noise Ratio

Supplied advice: The ratio of relevant to irrelevant information. Good designs have high signal-to-noise ratios.

Supplied agentic interpretation: Core design goal. Agents should maximize relevant information and remove noise from code, UI, logs, prompts, dashboards, and reports.

**Assessment: Apply or reinforce in this refactor.** Prioritize actionable information and move technical detail out of ordinary forms.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### U171 Similarity

Supplied advice: The brain automatically assumes elements that look alike are related.

Supplied agentic interpretation: Fundamental visual grouping principle. Similarity should encode actual relatedness; unrelated elements should remain perceptually distinct.

**Assessment: Apply or reinforce in this refactor.** Similar buttons indicate related actions; danger and primary actions remain distinct.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U172 Social Proof

Supplied advice: When people don’t know how to act, think, or feel, they tend to copy others.

Supplied agentic interpretation: Useful but ethically sensitive. Show authentic social proof with provenance; never fabricate popularity, ratings, consensus, or testimonials.

**Assessment: Do not apply to this app.** No popularity counts, testimonials or fabricated consensus are added.

No corresponding product feature is claimed.

### U173 Social Trap

Supplied advice: A tendency to pursue short-term gains that create long-term losses for the greater group.

Supplied agentic interpretation: Critical systems warning. Agents should model long-term collective costs and avoid optimizing local short-term rewards that degrade shared resources or ecosystems.

**Assessment: Do not apply to this app.** This local utility introduces no shared-resource reward system.

No corresponding product feature is claimed.

### U174 Status Quo Bias

Supplied advice: A preference for things as they are, even when a change would improve things.

Supplied agentic interpretation: Important change-management bias. Agents should distinguish legitimate migration cost from irrational resistance and provide reversible transitions and evidence for change.

**Assessment: Adapt with limits.** Preserve stored settings and capture conventions while improving navigation deliberately.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### U175 Stickiness

Supplied advice: Properties of information that increase recognition, recall, and voluntary sharing.

Supplied agentic interpretation: Useful for communication. Agents can make messages memorable through simplicity, concreteness, credibility, emotion, and story, but should not sacrifice accuracy.

**Assessment: Adapt with limits.** Use concise concrete instructions, without optimizing for viral sharing.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### U176 Storytelling

Supplied advice: Evoking imagery, emotions, and understanding through the presentation of events.

Supplied agentic interpretation: Powerful for explanation and product experience. Agents should use stories to communicate causality and user journeys while separating narrative from evidence.

**Assessment: Apply or reinforce in this refactor.** The X/Y research scenario explains cause and effect without invented user testimony.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### U177 Streetlight Effect

Supplied advice: A bias to search for things where it is easiest.

Supplied agentic interpretation: Essential research caution. Agents should not search only where tools make data easy to collect; actively seek missing evidence in authentic contexts.

**Assessment: Adapt with limits.** Inspect the native app as well as tests instead of relying only on easy DOM evidence.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U178 Structural Forms

Supplied advice: There are three ways to create rigid things: solids, frames, and shells.

Supplied agentic interpretation: Primarily physical engineering. The software analogue is to choose structural patterns according to robustness, efficiency, and enclosure needs rather than habit.

**Assessment: Do not apply to this app.** Physical solids, frames and shells do not prescribe software architecture.

No corresponding product feature is claimed.

### U179 Sunk Cost Effect

Supplied advice: The tendency to keep investing in an endeavor because of past investments in that endeavor.

Supplied agentic interpretation: Core anti-bias rule. Past effort must not justify continuing a failing approach; agents should evaluate future expected value from the current state.

**Assessment: Adapt with limits.** Change a design when evidence warrants it, not to justify time already spent.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U180 Supernormal Stimulus

Supplied advice: An exaggerated feature that elicits a stronger response than the real feature.

Supplied agentic interpretation: Ethically sensitive. Exaggerated cues can attract attention, but agents should avoid exploitative supernormal stimuli that drive compulsive behavior.

**Assessment: Do not apply to this app.** Avoid exaggerated attention cues that compete with research.

No corresponding product feature is claimed.

### U181 Survivorship Bias

Supplied advice: The tendency to overemphasize things that survive a selection process.

Supplied agentic interpretation: Essential evaluation principle. Agents should study failed, rejected, and missing cases alongside successes before inferring what causes good outcomes.

**Assessment: Agree and preserve existing behavior.** Include rejected, interrupted, locked and cancelled outcomes in verification.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U182 Swiss Cheese Model

Supplied advice: A model describing how risks combine to cause accidents and other bad outcomes.

Supplied agentic interpretation: Core safety architecture. Build multiple independent defenses and assume each layer can fail; use monitoring to close newly discovered gaps.

**Assessment: Agree and preserve existing behavior.** Retain independent checks at messages, configuration, paths, handles and receipts.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### U183 Symmetry

Supplied advice: A property of similar or exact correspondence between the configuration of elements.

Supplied agentic interpretation: Useful visual heuristic. Symmetry can communicate stability, but agents should use asymmetry when hierarchy, direction, or dynamism needs to be clearer.

**Assessment: Adapt with limits.** Use balanced alignment while allowing asymmetry for task hierarchy.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U184 Testing Pyramid

Supplied advice: A multilayered framework to systematize testing and reduce defects.

Supplied agentic interpretation: Core autonomous-development requirement. Maintain a balanced test pyramid with fast unit tests, integration coverage, end-to-end checks, and high-risk unhappy paths.

**Assessment: Apply or reinforce in this refactor.** Combine fast core checks, Windows integration and native runtime inspection.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U185 Threat Detection

Supplied advice: Threatening things are detected more efficiently than nonthreatening things.

Supplied agentic interpretation: Useful for safety alerts. Threat cues can rapidly capture attention, but agents should reserve them for real hazards to avoid anxiety and warning fatigue.

**Assessment: Adapt with limits.** Reserve problem emphasis for real failures without alarm fatigue.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### U186 Top-Down Lighting Bias

Supplied advice: A tendency to interpret objects as being lit from a single light source from above.

Supplied agentic interpretation: Useful visual convention. Agents can use top-left lighting for natural depth cues and deviate deliberately only when the intended effect is clear.

**Assessment: Do not apply to this app.** Lighting effects add no information to native controls.

No corresponding product feature is claimed.

### U187 Uncanny Valley

Supplied advice: Abstract and realistic depictions of human faces are appealing but faces in between are not.

Supplied agentic interpretation: Important for avatars and embodied agents. Prefer clearly stylized or convincingly realistic representations; near-human appearance with unnatural motion can damage trust.

**Assessment: Do not apply to this app.** There is no avatar or embodied agent to justify human resemblance.

No corresponding product feature is claimed.

### U188 Uncertainty Principle

Supplied advice: Measuring things can change them, often making the results invalid.

Supplied agentic interpretation: Essential measurement caution. Instrumentation can alter behavior, so agents should prefer low-intrusion telemetry and account for observer effects.

**Assessment: Adapt with limits.** Screenshots and synthetic checks may affect interaction; no intrusive telemetry is added.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### U189 Uniform Connectedness

Supplied advice: The brain automatically assumes elements connected by lines or boxes are related.

Supplied agentic interpretation: Fundamental grouping cue. Connected regions and lines should represent actual relationships and sequences, not merely decorative structure.

**Assessment: Apply or reinforce in this refactor.** Bound destination and rule sections according to actual relationships.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U190 User-Centered vs. User-Driven Design

Supplied advice: A focus on understanding and meeting user needs versus simply implementing user requests.

Supplied agentic interpretation: Core product principle. Agents should investigate the problem behind user requests and combine user evidence with technical, business, and ethical constraints.

**Assessment: Apply or reinforce in this refactor.** Use the clarified research objective rather than implementing every suggested pattern literally.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### U191 Veblen Effect

Supplied advice: A tendency to find a product more desirable because it has a high price.

Supplied agentic interpretation: Mostly commercial psychology and ethically sensitive. High price can signal status, but agents should not manipulate desirability through deceptive pricing or false exclusivity.

**Assessment: Do not apply to this app.** Status pricing and exclusivity are unrelated to this utility.

No corresponding product feature is claimed.

### U192 Visibility

Supplied advice: Locate important controls, information, and items to be clearly visible.

Supplied agentic interpretation: Fundamental. Critical state, available actions, and consequences should be visible; agents should not hide necessary controls or overwhelm users with everything at once.

**Assessment: Apply or reinforce in this refactor.** Keep main navigation, primary actions and results visible.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U193 Visuospatial Resonance

Supplied advice: A phenomenon in which different images are visible at different distances.

Supplied agentic interpretation: Niche visual technique. Agents may use distance-dependent imagery experimentally, but accessibility, privacy, and comprehension should be validated carefully.

**Assessment: Do not apply to this app.** Distance-dependent hidden imagery would undermine accessible instructions.

No corresponding product feature is claimed.

### U194 von Restorff Effect

Supplied advice: Uncommon things are easier to recall than common things.

Supplied agentic interpretation: Useful attention principle. Make truly important elements distinctive and keep emphasis scarce so salience remains meaningful.

**Assessment: Apply or reinforce in this refactor.** Reserve visual distinction for selected navigation and the primary completion action.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U195 Wabi-Sabi

Supplied advice: An aesthetic style that emphasizes naturalness, simplicity, and subtle imperfection.

Supplied agentic interpretation: Conditional aesthetic strategy. Subtle imperfection can add warmth and authenticity, but agents should apply it intentionally rather than introduce accidental inconsistency.

**Assessment: Do not apply to this app.** Intentional imperfection should not introduce inconsistent controls or ambiguous behavior.

No corresponding product feature is claimed.

### U196 Waist-to-Hip Ratio

Supplied advice: A preference for a particular ratio of waist size to hip size in men and women.

Supplied agentic interpretation: High bias risk and low general software value. Agents should not encode body-shape attractiveness norms unless a narrowly justified research context requires it.

**Assessment: Do not apply to this app.** Body-shape norms have no appropriate role in this software design.

No corresponding product feature is claimed.

### U197 Wayfinding

Supplied advice: The process of using spatial and environmental information to navigate to a destination.

Supplied agentic interpretation: Core navigation principle. Agents should test wayfinding in real contexts, make landmarks and routes legible, and learn from where users get lost.

**Assessment: Apply or reinforce in this refactor.** Use stable page names and explain how settings connect to browser capture.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### U198 Weakest Link

Supplied advice: An element designed to fail in order to protect more important elements from harm.

Supplied agentic interpretation: Core protection pattern. Deliberately choose safe failure points so damage is contained and more valuable components survive.

**Assessment: Agree and preserve existing behavior.** Reject unsupported or uncertain writes before risking more valuable user notes.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### U199 WYSIWYG

Supplied advice: What a person sees in a design context should be what they get in a delivery context.

Supplied agentic interpretation: Core developer-experience principle. Previews and simulations should match actual output closely, with explicit variants when one preview cannot represent all environments.

**Assessment: Apply or reinforce in this refactor.** Routing preview uses the actual resolver and identifies its matching rule.

Implementation or retained safeguard: [SettingsWindow.Routing.cs](../../src/BeamKeep.App/SettingsWindow.Routing.cs), [RoutingEngine.cs](../../src/BeamKeep.Core/RoutingEngine.cs).

### U200 Zeigarnik Effect

Supplied advice: Incomplete or interrupted tasks are more likely to hold attention and be remembered.

Supplied agentic interpretation: Useful for progress and engagement, but ethically sensitive. Incomplete-task cues can help users resume work; never manufacture endless incompletion to keep them compulsively engaged.

**Assessment: Adapt with limits.** Show real incomplete setup without manufacturing endless tasks or engagement loops.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

## The Pragmatic Programmer

### P001 Care About Your Craft

Supplied advice: Treat software quality as something worth caring about, not merely completing.

Supplied agentic interpretation: Essential, but it must be operationalized. An agent cannot 'care'; give it measurable quality gates, review criteria, and permission to stop when evidence is weak.

**Assessment: Apply or reinforce in this refactor.** Require successful checks, native inspection and a verified illustrated guide.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P002 Think! About Your Work

Supplied advice: Continuously examine the decisions you are making instead of working on autopilot.

Supplied agentic interpretation: Even more important for autonomous agents. Require explicit plan-check-act loops, assumption tracking, and post-change verification so the agent does not blindly continue a bad trajectory.

**Assessment: Apply or reinforce in this refactor.** Review each recommendation and inspect actual behavior rather than blindly restyling.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P003 You Have Agency

Supplied advice: Act proactively to improve your work, skills, environment, and career.

Supplied agentic interpretation: Translate agency into bounded autonomy: agents should proactively resolve blockers and improve local conditions, but only inside clearly delegated permissions and escalation rules.

**Assessment: Adapt with limits.** Act within this refactor; extra services and scheduled work are not implied.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P004 Provide Options, Don’t Make Lame Excuses

Supplied advice: When something goes wrong, bring viable recovery options instead of excuses.

Supplied agentic interpretation: Very suitable for agents: error reports should include diagnosis, evidence, attempted fixes, alternatives, and the safest next action rather than simply declaring failure.

**Assessment: Apply or reinforce in this refactor.** Provide specific recovery for conflicts, busy notes and invalid destinations.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### P005 Don’t Live with Broken Windows

Supplied advice: Repair visible defects and decay before they normalize further deterioration.

Supplied agentic interpretation: Critical for long-running agents. Agents should detect and log broken invariants, failing tests, dead code, and temporary hacks, then fix or explicitly quarantine them instead of silently compounding them.

**Assessment: Apply or reinforce in this refactor.** Repair misleading copy and incomplete-form submissions instead of normalizing them.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### P006 Be a Catalyst for Change

Supplied advice: Demonstrate a small working improvement to attract support for a larger change.

Supplied agentic interpretation: Useful for agents if constrained to reversible prototypes. An agent can build a small evidence-producing slice, but should not use a prototype as implicit authorization for a broader redesign.

**Assessment: Adapt with limits.** Use a runnable preview to demonstrate improvements before rebuilding the package.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P007 Remember the Big Picture

Supplied advice: Watch the overall system and project direction, not only the immediate task.

Supplied agentic interpretation: A major agentic requirement. Autonomous coders need persistent project-level context, explicit goals, dependency awareness, and periodic checks that local optimizations still serve the global objective.

**Assessment: Apply or reinforce in this refactor.** Keep end-to-end note taking central to page design and documentation.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### P008 Make Quality a Requirements Issue

Supplied advice: Define the required quality level as part of the product decision, not as an unlimited engineering pursuit.

Supplied agentic interpretation: Agents need a target quality profile: safety criticality, acceptable debt, performance thresholds, test depth, and release criteria. Otherwise they may overbuild or underbuild unpredictably.

**Assessment: Adapt with limits.** Validate a developer refactor without claiming full release or sync qualification.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P009 Invest Regularly in Your Knowledge Portfolio

Supplied advice: Continuously learn and diversify your technical knowledge.

Supplied agentic interpretation: For agents, the analogue is retrieval and capability refresh: consult authoritative documentation, inspect the current codebase, and update working assumptions rather than relying on stale model priors.

**Assessment: Adapt with limits.** Inspect current code and supplied advice; no speculative dependency refresh is needed.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P010 Critically Analyze What You Read and Hear

Supplied advice: Treat claims as hypotheses; verify sources, assumptions, and incentives.

Supplied agentic interpretation: Non-negotiable for agents. They should distinguish repository evidence, tool output, documentation, and inference; cross-check important claims and surface uncertainty instead of fabricating confidence.

**Assessment: Apply or reinforce in this refactor.** Evaluate tips critically and record disagreement instead of treating them as instructions.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P011 English is Just Another Programming Language

Supplied advice: Write natural-language requirements and documentation with the same precision you expect from code.

Supplied agentic interpretation: Arguably more important with AI agents because natural language is executable intent. Prompts, acceptance criteria, constraints, and definitions should be testable, scoped, and free of hidden assumptions.

**Assessment: Apply or reinforce in this refactor.** Use precise product terminology, outcome definitions and a feature glossary.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### P012 It’s Both What You Say and the Way You Say It

Supplied advice: Adapt communication to the audience, context, and purpose.

Supplied agentic interpretation: Agents should tailor summaries to the consumer: terse machine-readable logs for automation, concise decisions for engineers, and outcome-focused explanations for users—without changing the underlying facts.

**Assessment: Apply or reinforce in this refactor.** Separate user recovery copy from technical documentation.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### P013 Build Documentation In, Don’t Bolt It On

Supplied advice: Make documentation part of the development flow rather than a late cleanup task.

Supplied agentic interpretation: Ideal for agents: update docs, examples, changelogs, schemas, and architectural notes in the same change set, then validate that documentation still matches behavior.

**Assessment: Apply or reinforce in this refactor.** Update the guide and engineering notes alongside the implementation.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### P014 Good Design Is Easier to Change Than Bad Design

Supplied advice: Judge design partly by how cheaply and safely it accommodates change.

Supplied agentic interpretation: Excellent agentic heuristic: prefer structures that localize edits, expose contracts, and allow rollback. Agents especially benefit from designs where future modifications require smaller context windows.

**Assessment: Apply or reinforce in this refactor.** Localize future UI changes in page modules and shared components.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### P015 DRY—Don’t Repeat Yourself

Supplied advice: Avoid representing the same piece of knowledge in multiple independent places.

Supplied agentic interpretation: Agents should deduplicate invariants, schemas, and business rules, but avoid reflexive abstraction. They should first prove two pieces of code encode the same concept before merging them.

**Assessment: Apply or reinforce in this refactor.** Centralize mode knowledge while leaving unrelated code separate.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### P016 Make It Easy to Reuse

Supplied advice: Structure useful components so reuse is the path of least resistance.

Supplied agentic interpretation: Agents should expose stable, documented interfaces and composable modules when repeated use is demonstrated. They should not generate generic frameworks merely because reuse might occur later.

**Assessment: Apply or reinforce in this refactor.** Reuse real repeated controls instead of building a speculative general framework.

Implementation or retained safeguard: [Ui.cs](../../src/BeamKeep.App/Ui.cs), [Theme.xaml](../../src/BeamKeep.App/Theme.xaml), [popup.html](../../extension/popup.html), [popup.css](../../extension/popup.css).

### P017 Eliminate Effects Between Unrelated Things

Supplied advice: Keep unrelated components from influencing each other unexpectedly.

Supplied agentic interpretation: Particularly important for autonomous modification. Agents work more safely when modules have narrow dependencies, deterministic effects, and tests that reveal boundary violations.

**Assessment: Apply or reinforce in this refactor.** Separate editor persistence from presentation and keep failed changes local.

Implementation or retained safeguard: [ConfigurationEditor.cs](../../src/BeamKeep.Windows/ConfigurationEditor.cs), [ConfigurationStore.cs](../../src/BeamKeep.Windows/ConfigurationStore.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P018 There Are No Final Decisions

Supplied advice: Keep important technical choices reversible where feasible.

Supplied agentic interpretation: Agents should favor replaceable components, adapters, migration paths, feature flags, and reversible commits. Irreversible actions—data deletion, migrations, production changes—need stronger approval gates.

**Assessment: Apply or reinforce in this refactor.** Settings changes can be undone without changing existing notes.

Implementation or retained safeguard: [ConfigurationEditor.cs](../../src/BeamKeep.Windows/ConfigurationEditor.cs), [ConfigurationStore.cs](../../src/BeamKeep.Windows/ConfigurationStore.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P019 Forgo Following Fads

Supplied advice: Do not adopt technology merely because it is fashionable.

Supplied agentic interpretation: Vital for agents because model priors can over-recommend popular tools. Tool selection should be justified against repository fit, maintenance cost, compatibility, and current authoritative evidence.

**Assessment: Agree and preserve existing behavior.** Retain the repository's WPF and extension stack rather than adopting a new framework.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### P020 Use Tracer Bullets to Find the Target

Supplied advice: Build a thin, working end-to-end path early to validate direction.

Supplied agentic interpretation: Excellent for agents. First construct the smallest executable vertical slice, run it, inspect feedback, then expand. This sharply reduces autonomous drift and large speculative changes.

**Assessment: Apply or reinforce in this refactor.** Keep a runnable Windows-to-note path during the refactor.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P021 Prototype to Learn

Supplied advice: Use disposable prototypes to answer uncertain questions quickly.

Supplied agentic interpretation: Agents can prototype aggressively in sandboxes or branches, but must label artifacts as experiments and prevent exploratory code from silently becoming production code.

**Assessment: Adapt with limits.** Use a preview build for learning and distinguish sample content from user data.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P022 Program Close to the Problem Domain

Supplied advice: Express solutions in concepts and vocabulary that match the domain.

Supplied agentic interpretation: Agents benefit greatly from domain models, schemas, DSLs, and explicit glossaries. They should translate user intent into domain concepts before generating implementation details.

**Assessment: Apply or reinforce in this refactor.** Use destination, website rule, capture and local note as domain terms.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### P023 Estimate to Avoid Surprises

Supplied advice: Use estimation to expose uncertainty, scale, and risk—not to pretend precision.

Supplied agentic interpretation: Agents should estimate complexity and effort comparatively, identify uncertainty drivers, and revise estimates after evidence. They should not present confident timelines from sparse context.

**Assessment: Adapt with limits.** Keep scope bounded; no precise timeline estimate is invented.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P024 Iterate the Schedule with the Code

Supplied advice: Update plans and estimates as implementation reveals new information.

Supplied agentic interpretation: Agentic plans should be continuously recalculated after tests, dependency discoveries, failures, and scope changes. A static initial plan is especially dangerous for autonomous execution.

**Assessment: Adapt with limits.** Adapt subsequent work to build and runtime evidence rather than a fixed aesthetic plan.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P025 Keep Knowledge in Plain Text

Supplied advice: Prefer durable, inspectable, tool-friendly formats for important knowledge.

Supplied agentic interpretation: Perfect for agents: text-based configs, schemas, logs, prompts, manifests, and docs are easy to parse, version, diff, and reason over. Binary-only state reduces transparency.

**Assessment: Apply or reinforce in this refactor.** Keep the decision ledger, feature inventory and generation sources in text.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### P026 Use the Power of Command Shells

Supplied advice: Automate and compose routine operations through programmable command-line tools.

Supplied agentic interpretation: Foundational for coding agents. Deterministic CLI tools provide observable inputs/outputs, scripting, and reproducibility; agents should prefer them over fragile GUI interaction when equivalent functionality exists.

**Assessment: Apply or reinforce in this refactor.** Use existing deterministic build, test, packaging and verification scripts.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P027 Achieve Editor Fluency

Supplied advice: Become fast and precise with your primary editing environment.

Supplied agentic interpretation: For agents, 'editor fluency' means reliable structured editing: AST-aware changes where possible, targeted patches, search/navigation, and minimal diffs rather than wholesale file rewrites.

**Assessment: Apply or reinforce in this refactor.** Use scoped source searches and targeted patches rather than blind broad edits.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P028 Always Use Version Control

Supplied advice: Put all project artifacts needed to understand and reproduce work under version control.

Supplied agentic interpretation: Even more important for autonomous agents. Every change should be attributable, diffable, reversible, and preferably isolated in small commits or checkpoints before risky operations.

**Assessment: Adapt with limits.** Keep sources in the existing repository; do not claim commits for the currently untracked project.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P029 Fix the Problem, Not the Blame

Supplied advice: Focus debugging on causes and remedies rather than assigning fault.

Supplied agentic interpretation: Agents have no social need to blame; they should produce causal evidence, affected scope, and repair steps. Logs should describe what happened without inventing intent or fault.

**Assessment: Apply or reinforce in this refactor.** Errors explain the failed condition without blaming users.

Implementation or retained safeguard: [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs), [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs), [background.ts](../../extension/src/background.ts), [popup.ts](../../extension/src/popup.ts).

### P030 Don’t Panic

Supplied advice: Approach failures methodically instead of making uncontrolled changes.

Supplied agentic interpretation: Agents should have an explicit incident mode: stop broad edits, preserve logs/state, reproduce the failure, form hypotheses, and test one variable at a time.

**Assessment: Agree and preserve existing behavior.** Preserve notes and settings during failures instead of broad destructive recovery.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### P031 Failing Test Before Fixing Code

Supplied advice: Reproduce a bug with a failing test before implementing the fix.

Supplied agentic interpretation: A core autonomous rule: no bug fix should be considered validated until the agent has a reproducible failing case that becomes green after the change, where practical.

**Assessment: Apply or reinforce in this refactor.** Add meaningful regressions for new parsing, preview provenance and guarded undo.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P032 Read the Damn Error Message

Supplied advice: Start diagnosis by carefully reading the actual error and surrounding evidence.

Supplied agentic interpretation: Critical for agents. They should parse complete tool output, preserve stderr and stack traces, and avoid guessing from a truncated symptom when direct evidence is available.

**Assessment: Apply or reinforce in this refactor.** Inspect actual compiler and runtime output before changing code.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P033 “select” Isn’t Broken

Supplied advice: Assume mature foundational tools are more likely correct than your own code until evidence says otherwise.

Supplied agentic interpretation: Agents should rank hypotheses by base rates and evidence: inspect their own changes, inputs, environment, and API usage before claiming a widely used dependency is defective.

**Assessment: Adapt with limits.** Use native control behavior and check inputs before blaming platform tools.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P034 Don’t Assume It—Prove It

Supplied advice: Replace debugging assumptions with experiments and evidence.

Supplied agentic interpretation: Essential for autonomous agents. Each important conclusion should be tied to a test, command output, source inspection, or reproducible observation; unsupported guesses should remain labeled as hypotheses.

**Assessment: Apply or reinforce in this refactor.** Validate code, real windows and resulting artifacts independently of plausibility.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P035 Learn a Text Manipulation Language

Supplied advice: Use programmable text-processing tools to transform and inspect data efficiently.

Supplied agentic interpretation: Agents should exploit structured parsers first and text processing second. Regex, scripting, jq-like tools, and small programs are valuable when their transformations are testable and reversible.

**Assessment: Apply or reinforce in this refactor.** Parse DOCX content and use structured decision records with complete ID checks.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P036 You Can’t Write Perfect Software

Supplied advice: Design with the expectation that errors and unexpected conditions will occur.

Supplied agentic interpretation: Agents should assume generated code may be wrong. Build defense in depth: validation, tests, monitoring, rollback, bounded permissions, and explicit uncertainty rather than treating generation as correctness.

**Assessment: Agree and preserve existing behavior.** Keep validation, exclusive handles, uncertainty states and recovery snapshots.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### P037 Design with Contracts

Supplied advice: Make preconditions, postconditions, and invariants explicit at boundaries.

Supplied agentic interpretation: Especially valuable for agents. Contracts constrain generation, enable automated verification, and let agents reason locally about whether a change preserves system behavior.

**Assessment: Apply or reinforce in this refactor.** Keep stable mode IDs and validated configuration separate from UI labels.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### P038 Crash Early

Supplied advice: Fail quickly when continuing would propagate corruption or invalid state.

Supplied agentic interpretation: Agents should stop a workflow when core assumptions fail rather than improvise through corrupted state. Fail-fast should be paired with checkpointing, diagnostics, and safe recovery.

**Assessment: Agree and preserve existing behavior.** Invalid settings disable saving rather than being replaced with blank defaults.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### P039 Use Assertions to Prevent the Impossible

Supplied advice: Encode supposedly impossible conditions so violations become visible immediately.

Supplied agentic interpretation: Strong agentic technique: assertions and invariant checks give autonomous systems immediate feedback when their internal model of the code is wrong.

**Assessment: Apply or reinforce in this refactor.** Assert complete, consecutive tip coverage and test invariant boundaries.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P040 Finish What You Start

Supplied advice: Own resource lifecycles and reliably release what you acquire.

Supplied agentic interpretation: Agents should prefer scoped resource management and deterministic cleanup. Every automated workflow should close sessions, remove temporary artifacts, and leave the environment in a known state.

**Assessment: Agree and preserve existing behavior.** Retain scoped handles and clean up only task-owned preview sessions.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### P041 Act Locally

Supplied advice: Keep resource ownership and cleanup close to the code that uses them.

Supplied agentic interpretation: Agents benefit from local effects and local ownership: fewer distant dependencies mean smaller reasoning scope and safer automated edits.

**Assessment: Apply or reinforce in this refactor.** Own editor revisions and history within one service rather than global UI state.

Implementation or retained safeguard: [ConfigurationEditor.cs](../../src/BeamKeep.Windows/ConfigurationEditor.cs), [ConfigurationStore.cs](../../src/BeamKeep.Windows/ConfigurationStore.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P042 Take Small Steps—Always

Supplied advice: Make small changes, seek feedback, then adjust before proceeding.

Supplied agentic interpretation: A foundational rule for autonomy. Agents should use atomic tasks, small diffs, frequent tests, and checkpoints; the rate of trustworthy feedback should cap their execution speed.

**Assessment: Apply or reinforce in this refactor.** Make bounded changes and use compiler, tests and screenshots as feedback.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P043 Avoid Fortune-Telling

Supplied advice: Do not overdesign around speculative future requirements.

Supplied agentic interpretation: Agents are prone to speculative 'future-proofing.' They should solve current requirements, preserve extensibility through clean boundaries, and avoid building hypothetical features without evidence.

**Assessment: Agree and preserve existing behavior.** Preserve clean extension points without implementing speculative cloud adapters.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### P044 Decoupled Code Is Easier to Change

Supplied advice: Reduce unnecessary knowledge and dependency between components.

Supplied agentic interpretation: Very important for agents because local, decoupled modules fit within limited context and allow isolated validation. Agents should track dependency expansion as a risk signal.

**Assessment: Apply or reinforce in this refactor.** Decouple state transitions from WPF rendering.

Implementation or retained safeguard: [ConfigurationEditor.cs](../../src/BeamKeep.Windows/ConfigurationEditor.cs), [ConfigurationStore.cs](../../src/BeamKeep.Windows/ConfigurationStore.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P045 Tell, Don’t Ask

Supplied advice: Ask objects or components to perform behavior instead of extracting their internals to decide for them.

Supplied agentic interpretation: Apply the principle, not the syntax: agents should keep decisions near the component that owns the relevant knowledge rather than scattering policy across callers.

**Assessment: Adapt with limits.** The editor owns committing and undoing; avoid dogmatic object wrappers elsewhere.

Implementation or retained safeguard: [ConfigurationEditor.cs](../../src/BeamKeep.Windows/ConfigurationEditor.cs), [ConfigurationStore.cs](../../src/BeamKeep.Windows/ConfigurationStore.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P046 Don’t Chain Method Calls

Supplied advice: Avoid long dependency chains that make callers know too much about internal structure.

Supplied agentic interpretation: Agents should treat deep call/property chains as a maintainability smell and look for a stable boundary or helper API, while respecting deliberate fluent interfaces.

**Assessment: Adapt with limits.** Use narrow helpers where knowledge repeats; fluent LINQ is not banned mechanically.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### P047 Avoid Global Data

Supplied advice: Minimize mutable state that is accessible everywhere.

Supplied agentic interpretation: Critical for agents. Hidden global state undermines reproducibility and makes causal reasoning difficult; prefer explicit inputs, dependency injection, scoped state, and immutable values.

**Assessment: Apply or reinforce in this refactor.** Keep drafts, revisions and undo history scoped to the settings window or editor.

Implementation or retained safeguard: [ConfigurationEditor.cs](../../src/BeamKeep.Windows/ConfigurationEditor.cs), [ConfigurationStore.cs](../../src/BeamKeep.Windows/ConfigurationStore.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P048 If It’s Important Enough to Be Global, Wrap It in an API

Supplied advice: If shared global access is unavoidable, expose it through a controlled interface.

Supplied agentic interpretation: Agents should centralize unavoidable shared state behind narrow APIs with validation, logging, and tests so automated changes cannot mutate it arbitrarily.

**Assessment: Agree and preserve existing behavior.** Browser session state remains behind existing validated message handling.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### P049 Programming Is About Code, But Programs Are About Data

Supplied advice: Model data flow and transformations as first-class design concerns.

Supplied agentic interpretation: Very suitable for agents: begin by identifying inputs, outputs, schemas, invariants, and transformations. A clear data model often constrains implementation enough to reduce hallucinated architecture.

**Assessment: Apply or reinforce in this refactor.** Document the data path from selection through routing to Markdown.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### P050 Don’t Hoard State; Pass It Around

Supplied advice: Prefer explicit data flow over hidden pockets of mutable state.

Supplied agentic interpretation: Ideal for autonomous execution because state transitions become inspectable. Agents should favor immutable or explicitly passed context over implicit session memory and hidden side effects.

**Assessment: Apply or reinforce in this refactor.** Pass explicit configuration snapshots through guarded changes.

Implementation or retained safeguard: [ConfigurationEditor.cs](../../src/BeamKeep.Windows/ConfigurationEditor.cs), [ConfigurationStore.cs](../../src/BeamKeep.Windows/ConfigurationStore.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P051 Don’t Pay Inheritance Tax

Supplied advice: Avoid inheritance when it creates unnecessary coupling and rigidity.

Supplied agentic interpretation: Agents should not default to subclassing because patterns in training data make it familiar. Prefer composition and explicit interfaces unless substitutability is genuinely modeled by inheritance.

**Assessment: Apply or reinforce in this refactor.** Use composition and page modules rather than a custom hierarchy.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### P052 Prefer Interfaces to Express Polymorphism

Supplied advice: Depend on capabilities/contracts rather than concrete inheritance hierarchies.

Supplied agentic interpretation: Excellent for agentic code generation: explicit interfaces create clear contracts, mockable seams, and smaller replacement surfaces for iterative autonomous changes.

**Assessment: Adapt with limits.** Keep existing adapter contracts; a new abstraction is justified only by actual implementations.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### P053 Delegate to Services: Has-A Trumps Is-A

Supplied advice: Favor composition and delegation when one component can use another service.

Supplied agentic interpretation: Agents should compose small services with explicit ownership and boundaries. This makes generated changes easier to isolate, swap, test, and roll back.

**Assessment: Apply or reinforce in this refactor.** The window delegates persistence and revision ownership to ConfigurationEditor.

Implementation or retained safeguard: [ConfigurationEditor.cs](../../src/BeamKeep.Windows/ConfigurationEditor.cs), [ConfigurationStore.cs](../../src/BeamKeep.Windows/ConfigurationStore.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P054 Use Mixins to Share Functionality

Supplied advice: Share orthogonal behavior without forcing it into an inheritance taxonomy.

Supplied agentic interpretation: Agents should use mixins/traits only for genuinely orthogonal, well-bounded behavior and verify conflict/ordering semantics; composition is often easier to reason about autonomously.

**Assessment: Do not apply to this app.** Mixins would add ambiguity to this small C# application.

No corresponding product feature is claimed.

### P055 Parameterize Your App Using External Configuration

Supplied advice: Move environment-dependent policy and values out of hard-coded implementation.

Supplied agentic interpretation: Essential for autonomous deployments. Agents should separate secrets, environment values, feature switches, and policy from code, validate configuration schemas, and never invent credentials.

**Assessment: Agree and preserve existing behavior.** Retain data-driven destinations and rules with schema validation.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### P056 Analyze Workflow to Improve Concurrency

Supplied advice: Find independent activities before adding parallel execution.

Supplied agentic interpretation: Agents should construct dependency graphs and parallelize only independent tasks. Blind multi-agent parallelism can create merge conflicts, duplicated work, and inconsistent assumptions.

**Assessment: Adapt with limits.** Parallelize only independent tool work; no extra agent topology is introduced.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P057 Shared State Is Incorrect State

Supplied advice: Treat mutable state shared across concurrent execution as a major correctness risk.

Supplied agentic interpretation: Extremely relevant to multi-agent systems. Prefer isolated workspaces, message passing, immutable artifacts, and explicit merge protocols instead of multiple agents mutating the same files or memory.

**Assessment: Agree and preserve existing behavior.** Retain cross-process revision checks and exclusive note writes.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### P058 Random Failures Are Often Concurrency Issues

Supplied advice: Intermittent, timing-sensitive failures should raise suspicion of races and shared-state bugs.

Supplied agentic interpretation: Agents should automatically record timing, ordering, seeds, thread/task identifiers, and retries when a failure is intermittent; simply rerunning until green can conceal a real race.

**Assessment: Agree and preserve existing behavior.** Keep concurrent-write regressions and do not rerun away timing failures.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P059 Use Actors For Concurrency Without Shared State

Supplied advice: Coordinate concurrent work through isolated actors and messages.

Supplied agentic interpretation: A natural architecture for multi-agent development: give agents isolated state and communicate through typed tasks/artifacts. However, message contracts and conflict resolution still require design.

**Assessment: Do not apply to this app.** Actor infrastructure is unnecessary for a settings window and native host.

No corresponding product feature is claimed.

### P060 Use Blackboards to Coordinate Workflow

Supplied advice: Let independent workers coordinate through a shared, structured workspace of facts and tasks.

Supplied agentic interpretation: Highly applicable to agent swarms if the blackboard is structured, versioned, and provenance-aware. Avoid an unstructured shared scratchpad that becomes hidden global state.

**Assessment: Do not apply to this app.** A shared blackboard would introduce new state without a product need.

No corresponding product feature is claimed.

### P061 Listen to Your Inner Lizard

Supplied advice: Treat persistent unease or friction as a signal worth investigating.

Supplied agentic interpretation: Agents do not have intuition in the human sense; approximate it with anomaly signals: rising uncertainty, repeated failures, unexpected diffs, test instability, or conflicting evidence should trigger a pause and review.

**Assessment: Adapt with limits.** Unexpected output prompts inspection rather than treating intuition as proof.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P062 Don’t Program by Coincidence

Supplied advice: Understand why the code works instead of relying on accidental behavior.

Supplied agentic interpretation: Critical for agents, which can easily produce plausible code that passes one case. Require causal understanding through tests, documentation, contracts, and controlled experiments—not 'it ran once.'

**Assessment: Apply or reinforce in this refactor.** Explain each safeguard and verify actual results instead of relying on one lucky run.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P063 Estimate the Order of Your Algorithms

Supplied advice: Reason about how runtime and memory grow with input size.

Supplied agentic interpretation: Agents should state expected complexity for performance-sensitive code and compare it with existing constraints; generation should not be accepted merely because tests use tiny inputs.

**Assessment: Adapt with limits.** Bound lists and snapshots; no unmeasured throughput optimization is added.

Implementation or retained safeguard: [SettingsWindow.Destinations.cs](../../src/BeamKeep.App/SettingsWindow.Destinations.cs).

### P064 Test Your Estimates

Supplied advice: Measure real performance rather than trusting theoretical or intuitive estimates alone.

Supplied agentic interpretation: Agents should benchmark representative workloads, record baselines, and reject optimizations that do not measurably improve the relevant metric.

**Assessment: Defer pending need or evidence.** Broader performance benchmarking remains necessary before scale claims.

No corresponding product feature is claimed.

### P065 Refactor Early, Refactor Often

Supplied advice: Continuously improve structure before friction and debt become entrenched.

Supplied agentic interpretation: Agents can refactor frequently, but should do so in small, behavior-preserving commits with strong regression tests. Autonomous 'cleanup' without a goal can create needless churn.

**Assessment: Apply or reinforce in this refactor.** Refactor the monolithic settings code along responsibilities with regression protection.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### P066 Testing Is Not About Finding Bugs

Supplied advice: Use tests to shape design, confidence, and understanding—not only defect detection.

Supplied agentic interpretation: Especially important for agents: tests provide the external feedback channel that constrains generation and tells an autonomous workflow whether its model of the system is valid.

**Assessment: Apply or reinforce in this refactor.** Tests clarify stale edits, undo and routing invariants, beyond merely detecting defects.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P067 A Test Is the First User of Your Code

Supplied advice: Design APIs so they are easy to exercise from tests.

Supplied agentic interpretation: Agents should create or update tests early. If the code is difficult to instantiate, isolate, or observe, the agent should treat that as a design smell rather than fight the test harness.

**Assessment: Apply or reinforce in this refactor.** The editor can be exercised with a real temporary store without instantiating WPF.

Implementation or retained safeguard: [ConfigurationEditor.cs](../../src/BeamKeep.Windows/ConfigurationEditor.cs), [ConfigurationStore.cs](../../src/BeamKeep.Windows/ConfigurationStore.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P068 Build End-to-End, Not Top-Down or Bottom Up

Supplied advice: Grow the system through thin vertical slices that actually run across layers.

Supplied agentic interpretation: Ideal autonomous strategy: complete one narrow user-visible path through UI/API/domain/storage as applicable, validate it, then widen coverage. This prevents large disconnected code generation.

**Assessment: Apply or reinforce in this refactor.** Verify the runnable UI and existing capture pipeline together.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P069 Design to Test

Supplied advice: Make observability and controllability deliberate design properties.

Supplied agentic interpretation: Agents should prefer dependency injection, deterministic boundaries, controllable clocks/randomness, and inspectable outputs so automated validation can be reliable.

**Assessment: Apply or reinforce in this refactor.** Make editor state, history and conflict behavior inspectable in tests.

Implementation or retained safeguard: [ConfigurationEditor.cs](../../src/BeamKeep.Windows/ConfigurationEditor.cs), [ConfigurationStore.cs](../../src/BeamKeep.Windows/ConfigurationStore.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P070 Test Your Software, or Your Users Will

Supplied advice: Do not make production users the first serious testers of your assumptions.

Supplied agentic interpretation: Agents must not equate successful compilation with readiness. Run appropriate unit, integration, regression, security, and acceptance checks before proposing release.

**Assessment: Apply or reinforce in this refactor.** Run required suites and inspect the actual app before completion.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P071 Use Property-Based Tests to Validate Your Assumptions

Supplied advice: Test general invariants across many generated inputs, not only hand-picked examples.

Supplied agentic interpretation: Excellent for agents because it converts broad behavioral expectations into scalable feedback. Agents can infer candidate invariants, but humans should review critical properties to avoid testing the wrong thing thoroughly.

**Assessment: Adapt with limits.** Use explicit malformed inputs and boundary cases; no new property-test framework is necessary.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P072 Keep It Simple and Minimize Attack Surfaces

Supplied advice: Reduce unnecessary features, exposed interfaces, dependencies, and privileges.

Supplied agentic interpretation: Non-negotiable for autonomous agents. Use least privilege, minimal tools, narrow network/file access, small dependency sets, and deny-by-default capabilities, especially when agents can execute code.

**Assessment: Agree and preserve existing behavior.** Add no cloud accounts, telemetry, broad permissions or arbitrary script execution.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### P073 Apply Security Patches Quickly

Supplied advice: Treat known security fixes as time-sensitive maintenance.

Supplied agentic interpretation: Agents can accelerate dependency monitoring and patch preparation, but should verify compatibility, tests, provenance, and rollout safety rather than auto-upgrading blindly.

**Assessment: Defer pending need or evidence.** Dependency monitoring is release work; no unrequested recurring automation is created.

No corresponding product feature is claimed.

### P074 Name Well; Rename When Needed

Supplied advice: Use names that reveal intent and evolve them as understanding improves.

Supplied agentic interpretation: Agents should treat naming as semantic compression: prefer domain language, avoid vague generated names, and rename consistently across code, tests, docs, and schemas when concepts change.

**Assessment: Apply or reinforce in this refactor.** Rename UI concepts for clarity while preserving stored IDs and compatibility.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### P075 No One Knows Exactly What They Want

Supplied advice: Assume initial requirements are incomplete and will evolve through discovery.

Supplied agentic interpretation: Crucial for agents: do not silently fill ambiguity with model assumptions. Identify uncertainty, ask targeted questions when needed, and use reversible prototypes or defaults for low-risk gaps.

**Assessment: Adapt with limits.** Use the user's clarified intent and reversible low-risk choices without repeated interrogation.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### P076 Programmers Help People Understand What They Want

Supplied advice: Use technical exploration to help stakeholders refine the problem itself.

Supplied agentic interpretation: Agentic systems can surface edge cases, contradictions, and alternatives rapidly, but should present them as options for human decision rather than redefining product intent autonomously.

**Assessment: Apply or reinforce in this refactor.** Routing previews make the effect of website rules concrete.

Implementation or retained safeguard: [SettingsWindow.Routing.cs](../../src/BeamKeep.App/SettingsWindow.Routing.cs), [RoutingEngine.cs](../../src/BeamKeep.Core/RoutingEngine.cs).

### P077 Requirements Are Learned in a Feedback Loop

Supplied advice: Treat requirements as hypotheses refined through implementation and user feedback.

Supplied agentic interpretation: Agents should maintain traceability from requirement to implementation to observed feedback, and revise plans when evidence changes. Frozen prompts should not override newer validated information.

**Assessment: Adapt with limits.** Keep future feedback open without pretending synthetic checks validate every requirement.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P078 Work with a User to Think Like a User

Supplied advice: Develop direct empathy and understanding of actual user workflows.

Supplied agentic interpretation: Agents should ground implementation in user stories, examples, logs, support cases, and usability evidence when available. Simulated personas are useful only as hypotheses, not substitutes for real users.

**Assessment: Apply or reinforce in this refactor.** Ground the workflow in the user's browser research and Obsidian example.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### P079 Policy Is Metadata

Supplied advice: Represent changeable business rules as explicit data/configuration when appropriate.

Supplied agentic interpretation: Very useful for agents because explicit policy is inspectable and modifiable without invasive code changes. It needs schemas, validation, versioning, and secure control of who can alter it.

**Assessment: Agree and preserve existing behavior.** Rules and destinations remain explicit validated metadata.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### P080 Use a Project Glossary

Supplied advice: Maintain a shared vocabulary for important domain terms.

Supplied agentic interpretation: Extremely helpful for agents. A canonical glossary reduces ambiguity in prompts, code generation, naming, retrieval, and cross-agent communication; agents should update it when terminology changes.

**Assessment: Apply or reinforce in this refactor.** Include a glossary and consistent feature names in the illustrated guide.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).

### P081 Don’t Think Outside the Box—Find the Box

Supplied advice: Identify the real constraints before trying to solve an apparently impossible problem.

Supplied agentic interpretation: Agents should explicitly enumerate hard constraints, soft constraints, and inferred constraints, then test which are real. This prevents creative but invalid solutions that violate unstated requirements.

**Assessment: Agree and preserve existing behavior.** Respect current local NTFS constraints and distinguish future integrations.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### P082 Don’t Go into the Code Alone

Supplied advice: Use collaboration and continuous review instead of isolated implementation.

Supplied agentic interpretation: Autonomous agents should not be single-pass solo coders. Use independent review agents or verification passes, but preserve separation so reviewers do not merely echo the same reasoning and errors.

**Assessment: Adapt with limits.** Use verification passes and runtime evidence; supplied advice is not authorization to spawn agents.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P083 Agile Is Not a Noun; Agile Is How You Do Things

Supplied advice: Treat agility as a feedback-driven behavior, not a branded process or ceremony.

Supplied agentic interpretation: For agents, agility means short feedback loops, adaptive planning, and reversible execution—not mechanically following a workflow template after evidence says it is wrong.

**Assessment: Apply or reinforce in this refactor.** Adapt the refactor to observed results rather than following a style checklist mechanically.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P084 Maintain Small, Stable Teams

Supplied advice: Keep teams small enough to coordinate and stable enough to accumulate shared context.

Supplied agentic interpretation: For multi-agent systems, use a small persistent set of specialized roles rather than spawning an uncontrolled swarm. Stable responsibilities and shared protocols reduce coordination cost.

**Assessment: Do not apply to this app.** Team topology is not a feature of this local app.

No corresponding product feature is claimed.

### P085 Schedule It to Make It Happen

Supplied advice: Allocate explicit time for important recurring work instead of hoping it happens.

Supplied agentic interpretation: Agents should encode recurring maintenance as automation or scheduled tasks: dependency checks, test suites, documentation audits, cleanup, and retrospectives should not depend on memory.

**Assessment: Defer pending need or evidence.** Maintenance scheduling needs an explicit recurring-work request.

No corresponding product feature is claimed.

### P086 Organize Fully Functional Teams

Supplied advice: Give a team the capabilities needed to deliver outcomes without constant external handoffs.

Supplied agentic interpretation: Agentic teams should similarly be capability-complete for the delegated task—coding, testing, inspection, documentation, and validation—while clearly escalating actions that require human authority or unavailable expertise.

**Assessment: Adapt with limits.** Complete implementation, checks and documentation within available capabilities.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P087 Do What Works, Not What’s Fashionable

Supplied advice: Select practices empirically based on outcomes rather than methodology fashion.

Supplied agentic interpretation: Agents should evaluate workflows using measurable outcomes—defect rate, cycle time, review burden, reproducibility—then adapt. Do not imitate a popular 'agent framework' if simpler tools work better.

**Assessment: Apply or reinforce in this refactor.** Select simple native components that fit the repository rather than fashion.

Implementation or retained safeguard: [WriteModes.cs](../../src/BeamKeep.Windows/WriteModes.cs), [LocalMarkdownAdapter.cs](../../src/BeamKeep.Windows/LocalMarkdownAdapter.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### P088 Deliver When Users Need It

Supplied advice: Optimize delivery cadence for user and business needs, enabled by reliable infrastructure.

Supplied agentic interpretation: Agents can shorten delivery cycles, but release authority should remain policy-bound. Autonomous systems should make software releasable on demand, not necessarily deploy every change immediately.

**Assessment: Adapt with limits.** Rebuild reviewable local artifacts without automatically installing or publishing them.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P089 Use Version Control to Drive Builds, Tests, and Releases

Supplied advice: Connect repository changes to automated build, test, and deployment pipelines.

Supplied agentic interpretation: Perfect for agents. Commits become auditable triggers; CI supplies objective feedback; tags/branches/policies can define promotion. Agents should never bypass the pipeline for convenience.

**Assessment: Agree and preserve existing behavior.** Retain scripted package promotion and checksum verification as release evidence.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P090 Test Early, Test Often, Test Automatically

Supplied advice: Run automated tests continuously from the earliest useful stage.

Supplied agentic interpretation: This is the backbone of autonomous coding. Every meaningful agent change should trigger targeted tests quickly and broader suites before completion, with failures feeding directly back into the next step.

**Assessment: Apply or reinforce in this refactor.** Run appropriate core, Windows and extension regressions during this change.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P091 Coding Ain’t Done ’Til All the Tests Run

Supplied advice: Do not call a change complete until the relevant test suite passes.

Supplied agentic interpretation: Agents should use a formal done gate: required tests pass, no unexplained skips, static checks are clean, and any known limitations are explicitly reported.

**Assessment: Apply or reinforce in this refactor.** Do not call the refactor complete while relevant checks or guide inspection remain.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P092 Use Saboteurs to Test Your Testing

Supplied advice: Deliberately inject faults to see whether tests and resilience mechanisms detect them.

Supplied agentic interpretation: Excellent for mature autonomous pipelines: mutation testing, fault injection, chaos experiments, and controlled failure scenarios can expose false confidence. Keep sabotage isolated and reversible.

**Assessment: Agree and preserve existing behavior.** Retain controlled malformed-input, interruption, replay and failed-promotion probes.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P093 Test State Coverage, Not Code Coverage

Supplied advice: Prioritize meaningful system states and behaviors over percentage-of-lines metrics.

Supplied agentic interpretation: Agents should optimize for requirement/invariant/state coverage and risky transitions, using line coverage only as a secondary diagnostic. Metrics should not become targets detached from behavior.

**Assessment: Apply or reinforce in this refactor.** Prioritize meaningful save, conflict, undo and routing states over line-count metrics.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P094 Find Bugs Once

Supplied advice: When a defect appears, prevent the whole class of defect from recurring.

Supplied agentic interpretation: Agents should respond to bugs by adding regression tests, static rules, validators, linters, templates, or reusable safeguards so later autonomous runs cannot recreate the same failure pattern.

**Assessment: Apply or reinforce in this refactor.** Add regression coverage for the state changes introduced by this refactor.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P095 Don’t Use Manual Procedures

Supplied advice: Automate repeated operational and development procedures.

Supplied agentic interpretation: Core to agentic development. If an agent repeatedly follows a checklist, encode it as a script or pipeline with deterministic outputs; reserve judgment-heavy steps for explicit review.

**Assessment: Apply or reinforce in this refactor.** Keep repeated building, verification and guide generation scripted.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P096 Delight Users, Don’t Just Deliver Code

Supplied advice: Measure success by the user outcome, not by implementation completion.

Supplied agentic interpretation: Agents need outcome-oriented acceptance criteria and user feedback signals. They should not optimize for files changed, tickets closed, or tests passed when those metrics diverge from user value.

**Assessment: Apply or reinforce in this refactor.** Judge delivery by understandable note taking and usable instructions, not files changed.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [SettingsWindow.cs](../../src/BeamKeep.App/SettingsWindow.cs).

### P097 Sign Your Work

Supplied advice: Take visible ownership and pride in the quality of what you produce.

Supplied agentic interpretation: Agent-generated work needs provenance rather than pride: record which agent/model/workflow made changes, tools used, tests run, and unresolved risks so humans can audit and attribute decisions.

**Assessment: Apply or reinforce in this refactor.** Record source decisions, verification evidence and known limits with the work.

Implementation or retained safeguard: [test.ps1](../../test.ps1), [build.ps1](../../build.ps1), [package.ps1](../../package.ps1), [Program.cs](../../tests/BeamKeep.Core.Tests/Program.cs), [Program.cs](../../tests/BeamKeep.Windows.Tests/Program.cs).

### P098 First, Do No Harm

Supplied advice: Consider foreseeable consequences and protect users from avoidable harm.

Supplied agentic interpretation: This must be a hard agentic constraint: safety checks, privacy minimization, least privilege, rollback, human approval for high-impact actions, and refusal when a task would materially endanger users.

**Assessment: Agree and preserve existing behavior.** Preserve user files and strict boundaries throughout the redesign.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### P099 Don’t Enable Scumbags

Supplied advice: Refuse to build or facilitate clearly abusive or unethical uses.

Supplied agentic interpretation: Autonomous agents need explicit misuse boundaries and escalation. They should not optimize harmful objectives merely because a technically valid request can be implemented.

**Assessment: Adapt with limits.** Keep narrow user-initiated capture without adding abuse-oriented broad collection.

Implementation or retained safeguard: [SafeVault.cs](../../src/BeamKeep.Windows/SafeVault.cs), [NativeSession.cs](../../src/BeamKeep.Windows/NativeSession.cs), [OperationReservations.cs](../../src/BeamKeep.Windows/OperationReservations.cs), [background.ts](../../extension/src/background.ts).

### P100 Share it. Celebrate it. Build it.

Supplied advice: Actively create, share knowledge, celebrate progress, and shape the future you want.

Supplied agentic interpretation: For agents, the useful translation is constructive transparency: produce reusable artifacts, document lessons, share verified improvements, and leave the project easier for the next human or agent to understand.

**Assessment: Apply or reinforce in this refactor.** Leave a reusable feature guide and complete decision ledger for future work.

Implementation or retained safeguard: [SettingsWindow.Help.cs](../../src/BeamKeep.App/SettingsWindow.Help.cs), [README.md](../../README.md).
