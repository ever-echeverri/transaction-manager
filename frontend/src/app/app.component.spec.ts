import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { Router, provideRouter } from '@angular/router';
import { AppComponent } from './app.component';

@Component({ standalone: true, template: '' })
class DummyPageComponent {}

describe('AppComponent', () => {
  let fixture: ComponentFixture<AppComponent>;
  let router: Router;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AppComponent],
      providers: [
        provideRouter([
          { path: 'transactions/new', component: DummyPageComponent },
          { path: 'transactions/:id', component: DummyPageComponent },
          { path: 'transactions', component: DummyPageComponent }
        ]),
        provideNoopAnimations()
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(AppComponent);
    router = TestBed.inject(Router);
    fixture.detectChanges();
  });

  it('renders the brand, navigation and router outlet', () => {
    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Transaction Manager');
    expect(element.querySelector('.shell-brand')?.getAttribute('href')).toBe('/transactions');
    expect(element.querySelector('router-outlet')).not.toBeNull();
    expect(element.textContent).toContain('Transactions');
    expect(element.textContent).toContain('New transaction');
  });

  it('keeps both navigation links inactive outside transactions routes', () => {
    expect(fixture.componentInstance.isTransactionsActive()).toBe(false);
    expect(fixture.componentInstance.isNewTransactionActive()).toBe(false);
  });

  it('activates the transactions link on the list and detail routes', async () => {
    await router.navigateByUrl('/transactions');
    fixture.detectChanges();
    expect(fixture.componentInstance.isTransactionsActive()).toBe(true);
    expect(fixture.componentInstance.isNewTransactionActive()).toBe(false);

    await router.navigateByUrl('/transactions/abc123?tab=info');
    fixture.detectChanges();
    expect(fixture.componentInstance.isTransactionsActive()).toBe(true);
    expect(fixture.componentInstance.isNewTransactionActive()).toBe(false);
  });

  it('activates only the new transaction link on the create route', async () => {
    await router.navigateByUrl('/transactions/new');
    fixture.detectChanges();
    expect(fixture.componentInstance.isNewTransactionActive()).toBe(true);
    expect(fixture.componentInstance.isTransactionsActive()).toBe(false);

    const links = fixture.nativeElement.querySelectorAll('a');
    expect(links.length).toBeGreaterThan(0);
  });

  it('treats the detail route with query string as active ignoring the query', async () => {
    await router.navigateByUrl('/transactions/3fa85f64-5717-4562-b3fc-2c963f66afa6?foo=bar');
    fixture.detectChanges();
    expect(fixture.componentInstance.isTransactionsActive()).toBe(true);
    expect(fixture.componentInstance.isNewTransactionActive()).toBe(false);
  });
});
