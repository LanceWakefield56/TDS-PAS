import { tx } from '../i18n';

/** Help › Accessibility (0.48.0, ADR 0065): the accessibility statement – what BrightPAS does to meet WCAG 2.2 AA, and how to report a problem. */
export default function Accessibility() {
  const items = [
    'Every page works with the keyboard alone; "Skip to the page" is the first thing Tab reaches.',
    'Every form field has a label, and errors are read out by screen readers.',
    'Tables have headings and scroll areas can be reached with the keyboard.',
    'Text and buttons meet AA contrast in the light, dark and high-contrast looks.',
    'Pages still work at 200% zoom and on narrow screens (reflow).',
    'Nothing flashes, and nothing moves on its own when "reduce motion" is set.',
    'Screens can be shown in other languages, including right-to-left languages.',
    'Sign-in sessions warn before they time out.',
  ];
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Accessibility')}</h1><p className="muted">{tx('BrightPAS aims to meet WCAG 2.2 level AA.')}</p></div>
      <section className="card stack">
        <h2>{tx('What we do')}</h2>
        <ul>{items.map((i) => <li key={i}>{tx(i)}</li>)}</ul>
      </section>
      <section className="card stack">
        <h2>{tx('Known gaps')}</h2>
        <p>{tx('Some charts and drawings (for example body diagrams and picture annotation) need a mouse or touch. The same information can be typed in the notes.')}</p>
        <h2>{tx('Report a problem')}</h2>
        <p>{tx('Tell your system administrator. They can raise it with BrightPAS support.')}</p>
      </section>
    </div>
  );
}
