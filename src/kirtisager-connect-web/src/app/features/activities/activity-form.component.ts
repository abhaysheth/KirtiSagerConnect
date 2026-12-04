import { Component, inject, signal, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, NgForm } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { firstValueFrom } from 'rxjs';
import { requestId } from '../community/community.service';
import {
  Activity,
  ActivityKind,
  ActivityService,
  Notice,
  SocietyEvent,
  Ride,
  Photo,
  NoticeInput,
  EventInput,
  RideInput,
  Contact,
  label,
  failure,
  localInput,
  indiaInstant,
  noticeCategories,
  eventCategories,
  weekdays,
} from './activity.service';
@Component({
  selector: 'app-activity-form',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterLink,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatCheckboxModule,
  ],
  templateUrl: './activity-form.html',
  styleUrl: './activities.scss',
})
export class ActivityFormComponent implements OnDestroy {
  private api = inject(ActivityService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  kind: ActivityKind = this.route.snapshot.data['kind'];
  id = this.route.snapshot.paramMap.get('id');
  key = requestId();
  loading = signal(true);
  busy = signal(false);
  error = signal('');
  publisher = signal(false);
  saved: Activity | null = null;
  photos: Photo[] = [];
  pending: Array<{ file: File; url: string; key: string }> = [];
  pendingInput: NoticeInput | EventInput | RideInput | null = null;
  committed = false;
  scheduleLocked = false;
  allowed = true;
  title = '';
  description = '';
  category = 'General';
  priority = 'Normal';
  isPinned = false;
  expires = '';
  isOfficial = false;
  venue = '';
  starts = '';
  ends = '';
  deadline = '';
  capacity: number | null = null;
  contact: Contact = 'None';
  listingType: 'OfferRide' | 'NeedRide' = 'OfferRide';
  scheduleType: 'OneTime' | 'Recurring' = 'OneTime';
  pickup = '';
  destination = '';
  departureDate = '';
  departureTime = '';
  returnTime = '';
  days = 0;
  seats = 1;
  cost = 'NotSpecified';
  label = label;
  weekdays = weekdays;
  noticeCategories = noticeCategories;
  eventCategories = eventCategories;
  constructor() {
    this.category = this.kind === 'events' ? 'SocialGathering' : 'General';
    void this.load();
  }
  get heading() {
    return (
      (this.id ? 'Edit ' : '+ ') +
      (this.kind === 'notices'
        ? 'Society Notice'
        : this.kind === 'events'
          ? 'Society Event'
          : 'Carpool Ride')
    );
  }
  get frozen() {
    return this.busy() || !!this.pendingInput || this.committed;
  }
  async load() {
    try {
      const summary = await firstValueFrom(this.api.summary());
      this.publisher.set(summary.canPublishNotices);
      if (this.kind === 'notices' && !summary.canPublishNotices) {
        this.allowed = false;
        this.error.set('Publisher permission is required to manage notices.');
        return;
      }
      if (this.id) {
        this.saved = await firstValueFrom(this.api.detail(this.kind, this.id));
        if (this.kind === 'notices') {
          const n = this.saved as Notice;
          this.allowed = n.canManage;
          this.title = n.title;
          this.description = n.description;
          this.category = n.category;
          this.priority = n.priority;
          this.isPinned = n.isPinned;
          this.expires = localInput(n.expiresAt);
        }
        if (this.kind === 'events') {
          const e = this.saved as SocietyEvent;
          this.allowed = e.canEdit;
          this.title = e.title;
          this.description = e.description;
          this.category = e.category;
          this.isOfficial = e.isOfficial;
          this.venue = e.venue;
          this.starts = localInput(e.startsAt);
          this.ends = localInput(e.endsAt);
          this.deadline = localInput(e.rsvpDeadline);
          this.capacity = e.maximumParticipants;
          this.contact = e.contactPreference;
          this.scheduleLocked = e.scheduleLocked;
        }
        if (this.kind === 'carpool') {
          const r = this.saved as Ride;
          this.allowed = r.isOwner && r.status === 'Active';
          this.listingType = r.listingType;
          this.scheduleType = r.scheduleType;
          this.pickup = r.pickupLocation;
          this.destination = r.destination;
          this.departureDate = r.departureDate ?? '';
          this.departureTime = r.departureTime.slice(0, 5);
          this.returnTime = r.returnTime?.slice(0, 5) ?? '';
          this.days = r.recurringWeekdays;
          this.seats = r.seats;
          this.cost = r.costSharingPreference;
          this.description = r.description;
          this.contact = r.contactPreference;
        }
        if (!this.allowed) this.error.set('This entry is no longer available for editing.');
        if (this.kind !== 'carpool')
          this.photos = await firstValueFrom(this.api.photos(this.kind, this.id));
      }
    } catch (e) {
      this.allowed = false;
      this.error.set(failure(e));
    } finally {
      this.loading.set(false);
    }
  }
  toggleDay(index: number, checked: boolean) {
    this.days = checked ? this.days | (1 << index) : this.days & ~(1 << index);
  }
  hasDay(index: number) {
    return (this.days & (1 << index)) !== 0;
  }
  changeSchedule() {
    this.departureDate = '';
    this.days = 0;
  }
  selectFiles(event: Event) {
    const input = event.target as HTMLInputElement;
    const files = Array.from(input.files ?? []);
    input.value = '';
    if (this.frozen) return;
    const max = this.kind === 'notices' ? 3 : 1;
    if (
      files.length + this.pending.length + (this.kind === 'notices' ? this.photos.length : 0) >
      max
    ) {
      this.error.set('Choose at most ' + max + ' image(s).');
      return;
    }
    if (
      files.some(
        (f) =>
          f.size > 5 * 1024 * 1024 || !['image/jpeg', 'image/png', 'image/webp'].includes(f.type),
      )
    ) {
      this.error.set('Choose JPEG, PNG or WebP images up to 5 MB. Convert HEIC first.');
      return;
    }
    this.error.set('');
    this.pending.push(
      ...files.map((file) => ({ file, url: URL.createObjectURL(file), key: requestId() })),
    );
  }
  removePending(i: number) {
    URL.revokeObjectURL(this.pending[i].url);
    this.pending.splice(i, 1);
  }
  movePending(i: number) {
    if (i > 0) [this.pending[i - 1], this.pending[i]] = [this.pending[i], this.pending[i - 1]];
  }
  async removePhoto(photo: Photo) {
    if (!this.saved || this.frozen || !confirm('Remove this image?')) return;
    this.busy.set(true);
    try {
      this.saved = await firstValueFrom(this.api.removePhoto(this.kind, this.saved, photo));
      this.photos = this.photos.filter((p) => p.id !== photo.id);
    } catch (e) {
      this.error.set(failure(e));
    } finally {
      this.busy.set(false);
    }
  }
  async movePhoto(index: number) {
    if (!this.saved || index < 1 || this.frozen) return;
    const ordered = [...this.photos];
    [ordered[index - 1], ordered[index]] = [ordered[index], ordered[index - 1]];
    this.busy.set(true);
    try {
      this.saved = await firstValueFrom(
        this.api.orderPhotos(
          this.saved,
          ordered.map((p) => p.id),
        ),
      );
      this.photos = ordered;
    } catch (e) {
      this.error.set(failure(e));
    } finally {
      this.busy.set(false);
    }
  }
  payload(): NoticeInput | EventInput | RideInput {
    const common = {
      clientRequestId: this.key,
      concurrencyVersion: this.saved?.concurrencyVersion,
    };
    if (this.kind === 'notices')
      return {
        ...common,
        category: this.category,
        priority: this.priority,
        title: this.title.trim(),
        description: this.description.trim(),
        isPinned: this.isPinned,
        expiresAt: indiaInstant(this.expires),
      };
    if (this.kind === 'events')
      return {
        ...common,
        isOfficial: this.isOfficial,
        category: this.category,
        title: this.title.trim(),
        description: this.description.trim(),
        venue: this.venue.trim(),
        startsAt: indiaInstant(this.starts)!,
        endsAt: indiaInstant(this.ends),
        rsvpDeadline: indiaInstant(this.deadline),
        maximumParticipants: this.capacity === null ? null : Number(this.capacity),
        contactPreference: this.contact,
      };
    return {
      ...common,
      listingType: this.listingType,
      scheduleType: this.scheduleType,
      pickupLocation: this.pickup.trim(),
      destination: this.destination.trim(),
      departureDate: this.scheduleType === 'OneTime' ? this.departureDate : null,
      departureTime: this.departureTime + ':00',
      recurringWeekdays: this.scheduleType === 'Recurring' ? this.days : 0,
      returnTime: this.returnTime ? this.returnTime + ':00' : null,
      seats: Number(this.seats),
      costSharingPreference: this.cost,
      description: this.description.trim(),
      contactPreference: this.contact,
    };
  }
  async submit(form: NgForm) {
    if (this.busy() || !this.allowed) return;
    this.error.set('');
    if (!this.pendingInput && !this.committed) {
      if (form.invalid) {
        form.control.markAllAsTouched();
        this.error.set('Complete the required fields.');
        return;
      }
      if (
        this.kind === 'carpool' &&
        (this.contact === 'None' || (this.scheduleType === 'Recurring' && !this.days))
      ) {
        this.error.set(
          'Select at least one recurring weekday and a contact method where required.',
        );
        return;
      }
      try {
        this.pendingInput = this.payload();
      } catch {
        this.error.set('Enter valid dates and times.');
        return;
      }
    }
    this.busy.set(true);
    try {
      if (!this.committed) {
        this.saved = await firstValueFrom(this.api.save(this.kind, this.id, this.pendingInput!));
        this.committed = true;
        this.pendingInput = null;
      }
      while (this.pending.length) {
        const photo = this.pending[0];
        this.saved = await firstValueFrom(
          this.api.upload(this.kind, this.saved!, photo.file, photo.key),
        );
        URL.revokeObjectURL(photo.url);
        this.pending.shift();
      }
      await this.router.navigate(['/' + this.kind, this.saved!.id]);
    } catch (e: any) {
      if (!this.committed && e?.status >= 400 && e?.status < 500) {
        this.pendingInput = null;
        if (e.status === 403) this.allowed = false;
      }
      this.error.set(
        (this.committed ? 'Entry saved; image upload needs retry. ' : '') + failure(e),
      );
    } finally {
      this.busy.set(false);
    }
  }
  ngOnDestroy() {
    this.pending.forEach((p) => URL.revokeObjectURL(p.url));
  }
}
