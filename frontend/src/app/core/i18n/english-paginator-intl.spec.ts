import { EnglishPaginatorIntl } from './english-paginator-intl';

describe('EnglishPaginatorIntl', () => {
  let intl: EnglishPaginatorIntl;

  beforeEach(() => {
    intl = new EnglishPaginatorIntl();
  });

  it('exposes English labels for all paginator actions', () => {
    expect(intl.itemsPerPageLabel).toBe('Items per page');
    expect(intl.nextPageLabel).toBe('Next page');
    expect(intl.previousPageLabel).toBe('Previous page');
    expect(intl.firstPageLabel).toBe('First page');
    expect(intl.lastPageLabel).toBe('Last page');
  });

  it('returns zero of zero when there are no items', () => {
    expect(intl.getRangeLabel(0, 10, 0)).toBe('0 of 0');
  });

  it('returns zero of length when the page size is zero', () => {
    expect(intl.getRangeLabel(0, 0, 25)).toBe('0 of 25');
  });

  it('shows the range for a single page with one item', () => {
    expect(intl.getRangeLabel(0, 10, 1)).toBe('1 - 1 of 1');
  });

  it('shows the page range for intermediate pages', () => {
    expect(intl.getRangeLabel(0, 10, 25)).toBe('1 - 10 of 25');
    expect(intl.getRangeLabel(1, 10, 25)).toBe('11 - 20 of 25');
  });

  it('caps the end of the range at the total length on the last page', () => {
    expect(intl.getRangeLabel(2, 10, 25)).toBe('21 - 25 of 25');
  });
});
