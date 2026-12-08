import { Component, OnInit, inject, signal } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService, Category, Summary, Tx } from './api.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [FormsModule, CurrencyPipe, DatePipe],
  template: `
    <header class="top">
      <div class="wrap head">
        <h1>Expense Tracker</h1>
        <input type="month" [ngModel]="month()" (ngModelChange)="setMonth($event)" aria-label="Month" />
      </div>
    </header>

    <main class="wrap">
      @if (summary(); as s) {
        <section class="cards">
          <div class="card"><span>Income</span><strong class="pos">{{ s.income | currency }}</strong></div>
          <div class="card"><span>Expenses</span><strong class="neg">{{ s.expenses | currency }}</strong></div>
          <div class="card"><span>Balance</span><strong>{{ s.balance | currency }}</strong></div>
        </section>

        <div class="grid">
          <section class="panel">
            <h2>Spending by category</h2>
            @for (c of s.byCategory; track c.categoryId) {
              <div class="bar-row">
                <span class="bar-name">{{ c.category }}</span>
                <div class="bar"><i [style.width.%]="pct(c.total, s.expenses)"></i></div>
                <span class="bar-val">{{ c.total | currency }}</span>
              </div>
            } @empty {
              <p class="muted">No expenses this month.</p>
            }
          </section>

          <section class="panel">
            <h2>Add transaction</h2>
            <form (ngSubmit)="add()" class="form">
              <div class="seg">
                <label><input type="radio" name="t" [value]="0" [(ngModel)]="form.type" /> Expense</label>
                <label><input type="radio" name="t" [value]="1" [(ngModel)]="form.type" /> Income</label>
              </div>
              <input name="d" placeholder="Description" [(ngModel)]="form.description" maxlength="120" />
              <div class="two">
                <input name="a" type="number" min="0" step="0.01" placeholder="Amount" [(ngModel)]="form.amount" />
                <input name="dt" type="date" [(ngModel)]="form.date" />
              </div>
              <select name="c" [(ngModel)]="form.categoryId">
                @for (c of categories(); track c.id) { <option [ngValue]="c.id">{{ c.name }}</option> }
              </select>
              @if (error()) { <p class="err">{{ error() }}</p> }
              <button type="submit">Add</button>
            </form>
          </section>
        </div>
      }

      <section class="panel">
        <div class="list-head">
          <h2>Transactions</h2>
          <select [ngModel]="filter()" (ngModelChange)="setFilter($event)" aria-label="Filter by category">
            <option [ngValue]="0">All categories</option>
            @for (c of categories(); track c.id) { <option [ngValue]="c.id">{{ c.name }}</option> }
          </select>
        </div>
        <ul class="tx">
          @for (t of txs(); track t.id) {
            <li>
              <div>
                <b>{{ t.description }}</b>
                <small>{{ t.date | date: 'd MMM' }} · {{ t.category }}</small>
              </div>
              <span [class]="t.type === 'Income' ? 'pos' : 'neg'">
                {{ t.type === 'Income' ? '+' : '-' }}{{ t.amount | currency }}
              </span>
              <button class="x" (click)="remove(t)" aria-label="Delete">×</button>
            </li>
          } @empty {
            <li class="muted">Nothing here yet.</li>
          }
        </ul>
      </section>
    </main>
  `,
  styles: [`
    :host { display:block; min-height:100vh; background:#f4f6fb; color:#1c2333; font-family: system-ui, -apple-system, 'Segoe UI', Roboto, sans-serif; }
    .wrap { max-width: 960px; margin: 0 auto; padding: 0 16px; }
    .top { background:#fff; border-bottom:1px solid #e3e7f0; }
    .head { display:flex; justify-content:space-between; align-items:center; height:64px; }
    h1 { font-size:20px; margin:0; } h2 { font-size:16px; margin:0 0 14px; }
    main.wrap { padding-top:20px; padding-bottom:40px; display:grid; gap:16px; }
    input, select, button { font:inherit; padding:9px 11px; border:1px solid #d3d9e6; border-radius:8px; background:#fff; }
    .cards { display:grid; grid-template-columns:repeat(3,1fr); gap:12px; }
    .card { background:#fff; border:1px solid #e3e7f0; border-radius:12px; padding:16px; display:grid; gap:4px; }
    .card span { color:#667089; font-size:13px; } .card strong { font-size:24px; }
    .pos { color:#0f9d58; } .neg { color:#d93a3a; }
    .grid { display:grid; grid-template-columns:1.2fr 1fr; gap:16px; }
    .panel { background:#fff; border:1px solid #e3e7f0; border-radius:12px; padding:18px; }
    .bar-row { display:grid; grid-template-columns:90px 1fr 80px; gap:10px; align-items:center; margin:9px 0; font-size:14px; }
    .bar { background:#eef1f8; border-radius:99px; height:10px; overflow:hidden; } .bar i { display:block; height:100%; background:#4f6df5; border-radius:99px; }
    .bar-val { text-align:right; color:#667089; }
    .form { display:grid; gap:10px; } .two { display:grid; grid-template-columns:1fr 1fr; gap:10px; }
    .seg { display:flex; gap:16px; font-size:14px; } .seg input { padding:0; }
    button[type=submit] { background:#4f6df5; color:#fff; border-color:#4f6df5; cursor:pointer; font-weight:600; }
    .err { color:#d93a3a; margin:0; font-size:13px; }
    .list-head { display:flex; justify-content:space-between; align-items:center; margin-bottom:6px; } .list-head h2 { margin:0; }
    .tx { list-style:none; margin:0; padding:0; }
    .tx li { display:grid; grid-template-columns:1fr auto 32px; gap:12px; align-items:center; padding:11px 0; border-top:1px solid #eef1f8; }
    .tx li:first-child { border-top:0; } .tx small { display:block; color:#7a8399; margin-top:2px; }
    .x { border:0; background:none; color:#9aa3b8; font-size:20px; cursor:pointer; padding:0; }
    .muted { color:#7a8399; }
    main > *, .grid > *, .two > *, .form > * { min-width:0; }
    input, select { box-sizing:border-box; max-width:100%; }
    .form input:not([type=radio]), .form select { width:100%; }
    @media (max-width: 720px) { .grid { grid-template-columns:1fr; } .cards { grid-template-columns:1fr; } }
  `]
})
export class AppComponent implements OnInit {
  private api = inject(ApiService);

  month = signal(new Date().toISOString().slice(0, 7));
  filter = signal(0);
  categories = signal<Category[]>([]);
  txs = signal<Tx[]>([]);
  summary = signal<Summary | null>(null);
  error = signal('');

  form = { type: 0 as 0 | 1, description: '', amount: null as number | null, date: new Date().toISOString().slice(0, 10), categoryId: 0 };

  ngOnInit() {
    this.api.categories().subscribe(c => {
      this.categories.set(c);
      this.form.categoryId = (c.find(x => x.name === 'Food') ?? c[0])?.id ?? 0;
    });
    this.load();
  }

  load() {
    this.api.transactions(this.month(), this.filter() || undefined).subscribe(t => this.txs.set(t));
    this.api.summary(this.month()).subscribe(s => this.summary.set(s));
  }

  setMonth(m: string) { if (m) { this.month.set(m); this.load(); } }
  setFilter(id: number) { this.filter.set(id); this.load(); }
  pct(v: number, total: number) { return total ? Math.round((v / total) * 100) : 0; }

  add() {
    this.error.set('');
    this.api.add({ ...this.form, amount: Number(this.form.amount) }).subscribe({
      next: () => {
        this.form.description = ''; this.form.amount = null;
        this.setMonth(this.form.date.slice(0, 7)); this.load();
      },
      error: e => this.error.set(typeof e.error === 'string' ? e.error : 'Could not save the transaction.')
    });
  }

  remove(t: Tx) { this.api.remove(t.id).subscribe(() => this.load()); }
}
