import { Component, inject, signal, OnInit, OnDestroy } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { map, Subscription } from 'rxjs';
import { categories, DirectoryService, Entry, Kind } from './directory.service';

@Component({
  standalone: true,
  imports: [RouterLink, FormsModule, MatButtonModule],
  templateUrl: './directory.html',
  styleUrl: './directory.scss',
})
export class DirectoryComponent implements OnInit, OnDestroy {
  private api = inject(DirectoryService);
  private route = inject(ActivatedRoute);
  readonly kind: Kind = this.route.snapshot.data['kind'];
  readonly mode: string = this.route.snapshot.data['mode'];
  readonly business = this.kind === 'businesses';
  readonly categories = categories[this.kind];
  readonly heading =
    this.mode === 'mine'
      ? this.business
        ? 'My professions'
        : 'My Vendor Recommendations'
      : this.business
        ? 'Resident profession'
        : 'Trusted Vendors';
  rows = signal<Entry[]>([]);
  error = signal('');
  loading = signal(true);
  q = '';
  category = '';
  page = 1;
  private request?: Subscription;
  private params?: Subscription;
  ngOnInit() {
    this.params = this.route.paramMap.subscribe(() => this.load());
  }
  ngOnDestroy() {
    this.request?.unsubscribe();
    this.params?.unsubscribe();
  }
  load(page = 1) {
    this.request?.unsubscribe();
    this.page = page;
    this.error.set('');
    this.loading.set(true);
    this.rows.set([]);
    const id = this.route.snapshot.paramMap.get('id');
    const source = id
      ? this.api.detail(this.kind, id).pipe(map((row) => [row]))
      : this.mode !== 'mine'
        ? this.api.list(this.kind, this.q, this.category, page)
        : this.business
          ? this.api.myBusinesses()
          : this.api
              .myRecommendations()
              .pipe(map((items) => items.map((r) => ({ ...r.vendor, description: r.note }))));
    this.request = source.subscribe({
      next: (rows) => {
        this.rows.set(rows);
        this.loading.set(false);
      },
      error: (e) => {
        this.error.set(e.error?.message || 'Could not load the directory.');
        this.loading.set(false);
      },
    });
  }
  deactivate(row: Entry) {
    if (!window.confirm('Deactivate ' + row.name + ' and remove it from the directory?')) return;
    this.api
      .deactivate(row.id)
      .subscribe({
        next: () => this.load(),
        error: () => this.error.set('Could not deactivate the listing.'),
      });
  }
}
