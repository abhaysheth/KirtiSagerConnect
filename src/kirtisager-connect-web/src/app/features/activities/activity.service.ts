import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { environment } from '../../../environments/environment';
export type ActivityKind = 'notices' | 'events' | 'carpool';
export type Contact = 'None' | 'Call' | 'WhatsApp' | 'Both';
export interface Photo {
  id: string;
  displayOrder: number;
  url: string;
}
export interface Page<T> {
  items: T[];
  total: number;
  page: number;
  pageSize: number;
}
export interface NoticeInput {
  category: string;
  priority: string;
  title: string;
  description: string;
  isPinned: boolean;
  expiresAt: string | null;
  clientRequestId: string;
  concurrencyVersion?: string;
}
export interface Notice extends Omit<NoticeInput, 'clientRequestId'> {
  id: string;
  status: string;
  publishedAt: string;
  updatedAt: string;
  isRead: boolean;
  canManage: boolean;
  concurrencyVersion: string;
}
export interface EventInput {
  isOfficial: boolean;
  category: string;
  title: string;
  description: string;
  venue: string;
  startsAt: string;
  endsAt: string | null;
  rsvpDeadline: string | null;
  maximumParticipants: number | null;
  contactPreference: Contact;
  clientRequestId: string;
  concurrencyVersion?: string;
}
export interface SocietyEvent extends Omit<EventInput, 'clientRequestId'> {
  id: string;
  contactNumber: string | null;
  organizerName: string;
  status: string;
  classification: string;
  isOwner: boolean;
  canManage: boolean;
  canEdit: boolean;
  canParticipate: boolean;
  scheduleLocked: boolean;
  concurrencyVersion: string;
  goingCount: number;
  interestedCount: number;
  myParticipation: 'Going' | 'Interested' | null;
  images: Photo[];
}
export interface RideInput {
  listingType: 'OfferRide' | 'NeedRide';
  scheduleType: 'OneTime' | 'Recurring';
  pickupLocation: string;
  destination: string;
  departureDate: string | null;
  departureTime: string;
  recurringWeekdays: number;
  returnTime: string | null;
  seats: number;
  costSharingPreference: string;
  description: string;
  contactPreference: Contact;
  clientRequestId: string;
  concurrencyVersion?: string;
}
export interface Ride extends Omit<RideInput, 'clientRequestId'> {
  id: string;
  ownerName: string;
  contactNumber: string | null;
  timeZoneId: string;
  status: string;
  expiresAt: string;
  nextDeparture: string | null;
  isOwner: boolean;
  concurrencyVersion: string;
}
export type Activity = Notice | SocietyEvent | Ride;
export interface DashboardSummary {
  unreadNoticeCount: number;
  canPublishNotices: boolean;
  importantNotice: { id: string; title: string; priority: string; publishedAt: string } | null;
  upcomingEvent: {
    id: string;
    title: string;
    startsAt: string;
    venue: string;
    isOfficial: boolean;
  } | null;
}
export const noticeCategories = [
  'General',
  'Maintenance',
  'WaterSupply',
  'Electricity',
  'Security',
  'Festival',
  'Emergency',
  'Other',
];
export const eventCategories = [
  'Festival',
  'Sports',
  'Cultural',
  'SocialGathering',
  'SocietyMeeting',
  'KidsActivities',
  'HealthAndWellness',
  'Other',
];
export const weekdays = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];
export function label(value: string): string {
  return value.replace(/([a-z])([A-Z])/g, '$1 $2');
}
export function localInput(utc: string | null): string {
  if (!utc) return '';
  return new Date(new Date(utc).getTime() + 330 * 60000).toISOString().slice(0, 16);
}
export function indiaInstant(local: string): string | null {
  return local ? new Date(local + ':00+05:30').toISOString() : null;
}
export function failure(error: any): string {
  return (
    error?.error?.detail ||
    error?.error?.message ||
    'Unable to complete this request. Please try again.'
  );
}
@Injectable({ providedIn: 'root' })
export class ActivityService {
  private http = inject(HttpClient);
  private base = environment.apiBaseUrl;
  url(kind: ActivityKind) {
    return this.base + '/' + (kind === 'carpool' ? 'carpool/listings' : kind);
  }
  summary() {
    return this.http.get<DashboardSummary>(this.base + '/dashboard/summary');
  }
  list(kind: ActivityKind, mode: string, query: Record<string, string | number | boolean>) {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(query))
      if (value !== '') params = params.set(key, String(value));
    return this.http.get<Page<Activity>>(this.url(kind) + (mode === 'list' ? '' : '/' + mode), {
      params,
    });
  }
  detail(kind: ActivityKind, id: string) {
    return this.http.get<Activity>(this.url(kind) + '/' + id);
  }
  save(kind: ActivityKind, id: string | null, input: NoticeInput | EventInput | RideInput) {
    return id
      ? this.http.put<Activity>(this.url(kind) + '/' + id, input)
      : this.http.post<Activity>(this.url(kind), input);
  }
  status(kind: ActivityKind, item: Activity, status: string) {
    return this.http.patch<Activity>(
      this.url(kind) + '/' + item.id + '/status',
      kind === 'notices'
        ? { concurrencyVersion: item.concurrencyVersion }
        : { status, concurrencyVersion: item.concurrencyVersion },
    );
  }
  read(id: string) {
    return this.http.put<{ unreadCount: number }>(this.url('notices') + '/' + id + '/read', {});
  }
  rsvp(id: string, status: string | null) {
    const url = this.url('events') + '/' + id + '/participation';
    return status
      ? this.http.put<SocietyEvent>(url, { status })
      : this.http.delete<SocietyEvent>(url);
  }
  renew(item: Ride) {
    return this.http.post<Ride>(this.url('carpool') + '/' + item.id + '/renew', {
      concurrencyVersion: item.concurrencyVersion,
    });
  }
  report(kind: ActivityKind, id: string, reason: string, description: string) {
    return this.http.post(this.url(kind) + '/' + id + '/reports', { reason, description });
  }
  photos(kind: ActivityKind, id: string) {
    return this.http.get<Photo[]>(this.url(kind) + '/' + id + '/images');
  }
  upload(kind: ActivityKind, item: Activity, file: File, key: string) {
    const data = new FormData();
    data.append('file', file);
    data.append('concurrencyVersion', item.concurrencyVersion);
    data.append('clientRequestId', key);
    return this.http.post<Activity>(this.url(kind) + '/' + item.id + '/images', data);
  }
  removePhoto(kind: ActivityKind, item: Activity, photo: Photo) {
    return this.http.delete<Activity>(this.url(kind) + '/' + item.id + '/images/' + photo.id, {
      headers: { 'If-Match': item.concurrencyVersion },
    });
  }
  orderPhotos(item: Activity, ids: string[]) {
    return this.http.put<Activity>(this.url('notices') + '/' + item.id + '/images/order', {
      imageIds: ids,
      concurrencyVersion: item.concurrencyVersion,
    });
  }
}
