// The ViewModel of the path patterns zone of the Sources screen (PRD §19, Sources, zone 2; E2.8, E2.12): the path
// patterns of the space's traffic, their parameters named by path.naming v2 after the contract, the team's dictionary or
// the segment before, each confirmed or corrected once by a person, and the journal of these decisions. Every pattern,
// name and status comes from the HTTP resources. Every answer is dropped when the API changes or the screen ends before
// it comes. A decision always targets what the screen shows at the click: the pattern of the row, the text typed in the
// correction; its answer closes the correction only when that correction is still open on the same pattern with the same
// text, so that a correction opened or retyped meanwhile is kept. The focus moves onto the input when a correction
// opens; when it closes, onto the row of the pattern saved, else the button that opened it, else the title.
import { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import type { SourcesGateway } from '../application/SourcesGateway';
import type { PathPatterns } from '../../shared/kernel/foundry';
import { useOnChange } from '../../shared/useOnChange/useOnChange';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../shared/kernel/labels';
import { confirmable, correctable, decisionText, decisionTime, origin, status } from '../application/patterns';
import { useFocus, type FocusNode } from '../../shared/useFocus/useFocus';

export type PathPatternsViewModelInput = {
  api: SourcesGateway;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
};

type Node = FocusNode;
type Action = { text: string; ariaLabel: string; disabled: boolean; run: () => void; node: Node };

export type PathPatternsViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  titleNode: Node;
  // The algorithm that named the patterns, once they are read.
  algorithm: string | null;
  unreached: { key: string; text: string }[];
  table: {
    rows: {
      key: string;
      pattern: string;
      parameters: { key: string; name: string; origin: string }[];
      calls: string;
      observed: string[];
      status: { kind: string; text: string };
      confirm: Action | null;
      correct: Action | null;
      correction: {
        label: string;
        value: string;
        setValue: (value: string) => void;
        save: (event: FormEvent) => void;
        saveDisabled: boolean;
        cancel: () => void;
        inputNode: Node;
      } | null;
    }[];
    hidden: string | null;
  } | null;
  none: boolean;
  journal: { rows: { key: string; text: string; datetime: string; time: string }[] } | null;
};

export const usePathPatternsViewModel = ({ api, labels, onRefusal }: PathPatternsViewModelInput): PathPatternsViewModel => {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const notify = useRef({ onRefusal });
  // Written during the commit, before any answer or click reads it (handlers read it too: no useEffectEvent).
  useLayoutEffect(() => {
    notify.current = { onRefusal };
  }, [onRefusal]);

  const [list, setList] = useState<PathPatterns | null>(null);
  const [editing, setEditing] = useState<string | null>(null);
  const [corrected, setCorrected] = useState('');
  const [busy, setBusy] = useState(false);

  // The screen of one API: a new API, or the end of the screen, closes it.
  const scope = useRef(0);
  const deciding = useRef(false);
  // What the screen shows now, read when the person acts and when an answer comes.
  const now = useRef({ editing, corrected });
  useLayoutEffect(() => {
    now.current = { editing, corrected };
  }, [editing, corrected]);

  const { nodeOf, focusOn } = useFocus();
  const opener = useRef<string | null>(null);

  // A new API reads its own patterns, from the very render that shows it.
  useOnChange([api], () => {
    setList(null);
    setEditing(null);
    setCorrected('');
    setBusy(false);
  });

  // Closed during the commit of a new API, before any answer of the previous one can be read as current.
  useLayoutEffect(() => {
    const mine = ++scope.current;
    deciding.current = false;
    return () => {
      if (scope.current === mine) {
        scope.current++;
      }
    };
  }, [api]);

  useEffect(() => {
    const mine = scope.current;
    api.pathPatterns().then(
      read => mine === scope.current && setList(read),
      (error: unknown) => mine === scope.current && notify.current.onRefusal(refusalOf(error))
    );
  }, [api]);

  const close = (saved: string | null) => {
    focusOn(...(saved ? [`first:${saved}`] : []), ...(opener.current ? [opener.current] : []), 'title');
    opener.current = null;
    setEditing(null);
  };

  // One decision: the buttons are enabled again before the correction closes, so that the focus can go to one of them.
  const decide = async (action: () => Promise<PathPatterns>, closing: { pattern: string; typed: string } | null) => {
    if (deciding.current) {
      return;
    }
    deciding.current = true;
    const mine = scope.current;
    setBusy(true);
    try {
      const answer = await action();
      if (mine !== scope.current) {
        return;
      }
      setList(answer);
      notify.current.onRefusal(null);
      if (closing && now.current.editing === closing.pattern && now.current.corrected === closing.typed) {
        close(closing.typed.trim());
      } else if (now.current.editing !== null && !answer.patterns.some(each => each.pattern === now.current.editing)) {
        // Retyped meanwhile, and the answer renamed the pattern being edited: no row is left to correct.
        close(null);
      }
    } catch (error) {
      if (mine === scope.current) {
        notify.current.onRefusal(refusalOf(error));
      }
    } finally {
      if (mine === scope.current) {
        deciding.current = false;
        setBusy(false);
      }
    }
  };

  const edit = (pattern: string) => {
    opener.current = `correct:${pattern}`;
    focusOn('input');
    setEditing(pattern);
    setCorrected(pattern);
  };

  const save = (event: FormEvent) => {
    event.preventDefault();
    const { editing: target, corrected: typed } = now.current;
    if (target !== null) {
      void decide(() => api.correctPathPattern(target, typed), { pattern: target, typed });
    }
  };

  return {
    label,
    titleNode: nodeOf('title'),
    algorithm: list ? label('ui.sources.patterns.algorithm', list.algorithm) : null,
    unreached: (list?.unreached ?? []).map(source => ({ key: source, text: label(`ui.sources.patterns.unreached.${source}`) })),
    table: list && list.patterns.length > 0 ? {
      rows: list.patterns.map(pattern => {
        const shown = status(label, pattern);
        const row = pattern.pattern;
        const confirm = confirmable(pattern);
        return {
          key: row,
          pattern: row,
          parameters: pattern.parameters.map(parameter => ({
            key: parameter.name, name: `{${parameter.name}}`, origin: origin(label, parameter)
          })),
          calls: String(pattern.calls),
          observed: pattern.observed,
          status: shown,
          confirm: confirm ? {
            text: label('ui.sources.patterns.confirm'),
            ariaLabel: label('ui.sources.patterns.confirmOf', row),
            disabled: busy,
            run: () => void decide(() => api.confirmPathPattern(row), null),
            node: nodeOf(`first:${row}`)
          } : null,
          correct: correctable(pattern) ? {
            text: label('ui.sources.patterns.correct'),
            ariaLabel: label('ui.sources.patterns.correctOf', row),
            disabled: busy,
            run: () => edit(row),
            node: confirm ? nodeOf(`correct:${row}`) : nodeOf(`correct:${row}`, `first:${row}`)
          } : null,
          correction: editing === row ? {
            label: label('ui.sources.patterns.corrected', row),
            value: corrected,
            setValue: setCorrected,
            save,
            saveDisabled: busy,
            cancel: () => close(null),
            inputNode: nodeOf('input')
          } : null
        };
      }),
      hidden: list.hidden > 0 ? label('ui.sources.patterns.hidden', list.hidden) : null
    } : null,
    none: list !== null && list.patterns.length === 0,
    journal: list ? {
      rows: list.decisions.map((decision, index) => ({
        key: String(list.decisions.length - index),
        text: decisionText(label, decision),
        datetime: decision.decidedAt,
        time: decisionTime(decision.decidedAt)
      }))
    } : null
  };
};
