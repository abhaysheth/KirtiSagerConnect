import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { combineLatest, firstValueFrom } from 'rxjs';
import {
  Activity,
  ActivityKind,
  ActivityService,
  Notice,
  SocietyEvent,
  Ride,
  Photo,
  label,
  failure,
  noticeCategories,
  eventCategories,
  weekdays,
} from './activity.service';
@Component({
  selector: 'app-activity',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterLink,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
  ],
  templateUrl: './activity.html',
  styleUrl: './activities.scss',
})
export class ActivityComponent {
  private api = inject(ActivityService);
  private route = inject(ActivatedRoute);
  kind: ActivityKind = 'notices';
  mode = 'list';
  id: string | null = null;
  loading = signal(true);
  busy = signal(false);
  error = signal('');
  message = signal('');
  items = signal<Activity[]>([]);
  item = signal<Activity | null>(null);
  photos = signal<Photo[]>([]);
  publisher = signal(false);
  page = 1;
  total = 0;
  pageSize = 12;
  q = '';
  category = '';
  priority = '';
  read = '';
  period = 'upcoming';
  official = '';
  participation = 'Going';
  pickup = '';
  destination = '';
  listingType = '';
  scheduleType = '';
  status = '';
  reportOpen = false;
  reason = 'Spam';
  reportText = '';
  label = label;
  noticeCategories = noticeCategories;
  eventCategories = eventCategories;
  constructor() {
    combineLatest([this.route.data, this.route.paramMap])
      .pipe(takeUntilDestroyed())
      .subscribe(([data, params]) => {
        this.kind = data['kind'];
        this.mode = data['mode'] ?? 'list';
        this.id = params.get('id');
        this.page = 1;
        this.period = this.mode === 'list' ? 'upcoming' : 'all';
        this.load();
      });
  }
  get title() {
    return this.kind === 'notices'
      ? 'Society Notices'
      : this.kind === 'events'
        ? 'Society Events'
        : 'Carpool';
  }
  get notice() {
    return this.item() as Notice | null;
  }
  get event() {
    return this.item() as SocietyEvent | null;
  }
  get ride() {
    return this.item() as Ride | null;
  }
  asNotice(a: Activity) {
    return a as Notice;
  }
  asEvent(a: Activity) {
    return a as SocietyEvent;
  }
  asRide(a: Activity) {
    return a as Ride;
  }
  heading(a: Activity) {
    return this.kind === 'carpool'
      ? (a as Ride).pickupLocation + ' → ' + (a as Ride).destination
      : (a as Notice | SocietyEvent).title;
  }
  days(mask: number) {
    return weekdays.filter((_, i) => (mask & (1 << i)) !== 0).join(', ');
  }
  private loadId = 0;
  async load() {
    const run = ++this.loadId;
    this.loading.set(true);
    this.error.set('');
    this.item.set(null);
    this.photos.set([]);
    try {
      const summary = await firstValueFrom(this.api.summary());
      if (run !== this.loadId) return;
      this.publisher.set(summary.canPublishNotices);
      if (this.id) {
        const item = await firstValueFrom(this.api.detail(this.kind, this.id));
        if (run !== this.loadId) return;
        this.item.set(item);
        if (this.kind !== 'carpool') {
          const photos = await firstValueFrom(this.api.photos(this.kind, this.id));
          if (run !== this.loadId) return;
          this.photos.set(photos);
        }
        if (this.kind === 'notices' && item.status === 'Published') {
          await firstValueFrom(this.api.read(this.id));
          if (run === this.loadId) this.item.set({ ...item, isRead: true } as Notice);
        }
      } else {
        const query: Record<string, string | number | boolean> = {
          page: this.page,
          pageSize: this.pageSize,
        };
        if (this.kind === 'notices') {
          Object.assign(query, { q: this.q, category: this.category, priority: this.priority });
          if (this.read !== '') query['isRead'] = this.read;
        }
        if (this.kind === 'events')
          Object.assign(query, {
            q: this.q,
            category: this.category,
            period: this.period,
            isOfficial: this.official,
            participation: this.participation,
          });
        if (this.kind === 'carpool')
          Object.assign(query, {
            pickup: this.pickup,
            destination: this.destination,
            listingType: this.listingType,
            scheduleType: this.scheduleType,
            status: this.status,
          });
        const data = await firstValueFrom(this.api.list(this.kind, this.mode, query));
        if (run !== this.loadId) return;
        this.items.set(data.items);
        this.total = data.total;
      }
    } catch (e) {
      if (run === this.loadId) this.error.set(failure(e));
    } finally {
      if (run === this.loadId) this.loading.set(false);
    }
  }
  search() {
    this.page = 1;
    this.load();
  }
  next(delta: number) {
    this.page += delta;
    this.load();
  }
  async action(work: () => Promise<Activity>, success: string) {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    this.message.set('');
    try {
      this.item.set(await work());
      this.message.set(success);
    } catch (e) {
      this.error.set(failure(e));
    } finally {
      this.busy.set(false);
    }
  }
  changeStatus(status: string) {
    const item = this.item();
    if (
      !item ||
      !confirm(
        label(status) +
          ' this ' +
          (this.kind === 'notices' ? 'notice' : this.kind === 'events' ? 'event' : 'ride') +
          '?',
      )
    )
      return;
    this.action(() => firstValueFrom(this.api.status(this.kind, item, status)), 'Status updated.');
  }
  rsvp(status: string | null) {
    const item = this.item();
    if (item)
      this.action(
        () => firstValueFrom(this.api.rsvp(item.id, status)),
        status ? 'Your response is ' + status + '.' : 'Your response was withdrawn.',
      );
  }
  renew() {
    const item = this.ride;
    if (item) this.action(() => firstValueFrom(this.api.renew(item)), 'Ride renewed.');
  }
  async report() {
    if (!this.id || this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    try {
      await firstValueFrom(this.api.report(this.kind, this.id, this.reason, this.reportText));
      this.message.set('Report received privately.');
      this.reportOpen = false;
    } catch (e) {
      this.error.set(failure(e));
    } finally {
      this.busy.set(false);
    }
  }
}
