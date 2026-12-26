// Accounting (ADR 0110): the menu entry. The books are the shared accounting app's own pages under /accounting/, so this leaves BrightPAS's
// screens and opens them. They have a "Back to BrightPAS" link.
import { useEffect } from 'react';
import { tx } from '../i18n';

export function OpenAccounting() {
  useEffect(() => { window.location.replace('/accounting/'); }, []);
  return <p>{tx('Opening accounting…')} <a href="/accounting/">{tx('Open accounting')}</a></p>;
}
