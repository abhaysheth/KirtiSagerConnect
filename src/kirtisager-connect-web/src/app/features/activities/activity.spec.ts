import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { of, throwError, Subject } from 'rxjs';
import {
  ActivityService,
  SocietyEvent,
  Ride,
  Notice,
  indiaInstant,
  localInput,
} from './activity.service';
import { ActivityComponent } from './activity.component';
import { ActivityFormComponent } from './activity-form.component';
import { HomeDashboardComponent } from '../dashboard/home-dashboard.component';
import { AuthService } from '../../core/services/auth.service';
const summary = {
  unreadNoticeCount: 2,
  canPublishNotices: false,
  importantNotice: null,
  upcomingEvent: null,
};
const event: SocietyEvent = {
  id: 'event',
  isOfficial: false,
  category: 'Sports',
  title: 'Badminton',
  description: 'Friendly games',
  venue: 'Court',
  startsAt: '2026-12-10T03:30:00Z',
  endsAt: null,
  rsvpDeadline: null,
  maximumParticipants: 2,
  contactPreference: 'None',
  contactNumber: null,
  organizerName: 'Test Resident',
  status: 'Published',
  classification: 'Upcoming',
  isOwner: false,
  canManage: false,
  canEdit: false,
  canParticipate: true,
  scheduleLocked: false,
  concurrencyVersion: 'v1',
  goingCount: 0,
  interestedCount: 0,
  myParticipation: null,
  images: [],
};
const notice: Notice = {
  id: 'notice',
  category: 'General',
  priority: 'Important',
  title: 'Water update',
  description: 'Read this notice',
  isPinned: false,
  expiresAt: null,
  status: 'Published',
  publishedAt: '2026-12-04T00:00:00Z',
  updatedAt: '2026-12-04T00:00:00Z',
  isRead: false,
  canManage: false,
  concurrencyVersion: 'v1',
};
const empty = { items: [], total: 0, page: 1, pageSize: 12 };
function view(kind = 'events', mode = 'detail', api: any = {}) {
  const params = convertToParamMap(mode === 'detail' ? { id: 'event' } : {});
  TestBed.configureTestingModule({
    imports: [ActivityComponent],
    providers: [
      provideRouter([]),
      { provide: ActivatedRoute, useValue: { data: of({ kind, mode }), paramMap: of(params) } },
      {
        provide: ActivityService,
        useValue: {
          summary: () => of(summary),
          detail: () => of(kind === 'notices' ? notice : event),
          photos: () => of([]),
          list: () => of(empty),
          read: () => of({ unreadCount: 1 }),
          ...api,
        },
      },
    ],
  });
  return TestBed.createComponent(ActivityComponent);
}
function form(kind = 'events', api: any = {}) {
  TestBed.configureTestingModule({
    imports: [ActivityFormComponent],
    providers: [
      provideRouter([]),
      {
        provide: ActivatedRoute,
        useValue: { snapshot: { data: { kind }, paramMap: convertToParamMap({}) } },
      },
      { provide: ActivityService, useValue: { summary: () => of(summary), ...api } },
    ],
  });
  return TestBed.createComponent(ActivityFormComponent);
}
describe('Release 5 screens', () => {
  afterEach(() => TestBed.resetTestingModule());
  it('keeps organizer contact private by default and offers RSVP', async () => {
    const f = view();
    await f.whenStable();
    f.detectChanges();
    expect(f.nativeElement.querySelector('a[href^="tel:"]')).toBeNull();
    expect(f.nativeElement.textContent).toContain('Going');
    expect(f.nativeElement.textContent).toContain('Not responded');
  });
  it('updates Going counts and permits withdrawal', async () => {
    const rsvp = vi.fn((id: string, status: string | null) =>
      of({ ...event, goingCount: status ? 1 : 0, myParticipation: status }),
    );
    const f = view('events', 'detail', { rsvp });
    await f.whenStable();
    await f.componentInstance.rsvp('Going');
    await f.whenStable();
    f.detectChanges();
    expect(f.componentInstance.event?.goingCount).toBe(1);
    f.componentInstance.rsvp(null);
    await f.whenStable();
    expect(f.componentInstance.event?.myParticipation).toBeNull();
  });
  it('shows capacity conflicts without erasing the event', async () => {
    const f = view('events', 'detail', {
      rsvp: () => throwError(() => ({ status: 409, error: { detail: 'This event is full.' } })),
    });
    await f.whenStable();
    f.componentInstance.rsvp('Going');
    await f.whenStable();
    f.detectChanges();
    expect(f.nativeElement.textContent).toContain('This event is full.');
    expect(f.componentInstance.event?.id).toBe('event');
  });
  it('marks a successfully opened notice read', async () => {
    const read = vi.fn(() => of({ unreadCount: 1 }));
    const f = view('notices', 'detail', { read });
    await f.whenStable();
    expect(read).toHaveBeenCalled();
    expect(f.componentInstance.notice?.isRead).toBe(true);
    f.detectChanges();
    expect(f.nativeElement.textContent).not.toContain('+ Publish Notice');
  });
  it('shows loading, empty and failed search states', async () => {
    const pending = new Subject<any>();
    const f = view('events', 'list', { list: () => pending });
    await f.whenStable();
    f.detectChanges();
    expect(f.nativeElement.textContent).toContain('Loading');
    pending.error({ error: { detail: 'Search unavailable' } });
    await f.whenStable();
    f.detectChanges();
    expect(f.nativeElement.textContent).toContain('Search unavailable');
    expect(f.componentInstance.loading()).toBe(false);
  });
  it('sends selected event filters and page reset', async () => {
    const list = vi.fn(() => of(empty));
    const f = view('events', 'list', { list });
    await f.whenStable();
    f.componentInstance.q = 'sports';
    f.componentInstance.period = 'past';
    f.componentInstance.page = 3;
    f.componentInstance.search();
    await f.whenStable();
    expect(list).toHaveBeenLastCalledWith(
      'events',
      'list',
      expect.objectContaining({ q: 'sports', period: 'past', page: 1 }),
    );
  });
  it('denies the notice form to ordinary users', async () => {
    const f = form('notices');
    await f.whenStable();
    f.detectChanges();
    expect(f.componentInstance.allowed).toBe(false);
    expect(f.nativeElement.textContent).toContain('Publisher permission');
    expect(f.nativeElement.querySelector('form')).toBeNull();
  });
  it('offers official events only to publishers and starts contacts private', async () => {
    const f = form();
    await f.whenStable();
    f.detectChanges();
    expect(f.componentInstance.contact).toBe('None');
    expect(f.nativeElement.textContent).not.toContain('Official society event');
  });
  it('changes carpool fields and requires explicit contact consent', async () => {
    const f = form('carpool');
    await f.whenStable();
    f.detectChanges();
    await f.whenStable();
    const select = f.nativeElement.querySelector('[name="scheduleType"]') as HTMLSelectElement;
    select.value = 'Recurring';
    select.dispatchEvent(new Event('change'));
    await f.whenStable();
    f.detectChanges();
    expect(f.nativeElement.querySelector('[name="departureDate"]')).toBeNull();
    expect(f.nativeElement.textContent).toContain('Travel days');
    await f.componentInstance.submit({ invalid: false } as any);
    expect(f.componentInstance.error()).toContain('contact method');
    f.componentInstance.toggleDay(1, true);
    expect(f.componentInstance.hasDay(1)).toBe(true);
    expect(f.componentInstance.departureDate).toBe('');
  });
  it('retains the same creation key after an uncertain response', async () => {
    const save = vi.fn(() => throwError(() => ({ status: 0 })));
    const f = form('events', { save });
    await f.whenStable();
    const c = f.componentInstance;
    c.title = 'Test';
    c.description = 'Description';
    c.venue = 'Hall';
    c.starts = '2026-12-10T09:00';
    await c.submit({ invalid: false } as any);
    const first = save.mock.calls[0];
    await c.submit({ invalid: false } as any);
    expect(save.mock.calls[1]).toEqual(first);
    expect(c.frozen).toBe(true);
  });
  it('rejects oversized and HEIC photos before upload', async () => {
    const f = form('events');
    await f.whenStable();
    f.componentInstance.selectFiles({
      target: { files: [new File(['x'], 'photo.heic', { type: 'image/heic' })], value: '' },
    } as unknown as Event);
    expect(f.componentInstance.pending.length).toBe(0);
    expect(f.componentInstance.error()).toContain('Convert HEIC');
  });
  it('converts India schedule inputs independently of device timezone', () => {
    expect(indiaInstant('2026-12-10T09:00')).toBe('2026-12-10T03:30:00.000Z');
    expect(localInput('2026-12-10T03:30:00Z')).toBe('2026-12-10T09:00');
  });
  it('keeps dashboard navigation usable when the summary fails', async () => {
    TestBed.configureTestingModule({
      imports: [HomeDashboardComponent],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: { currentUser$: of(null) } },
        {
          provide: ActivityService,
          useValue: { summary: () => throwError(() => new Error('offline')) },
        },
      ],
    });
    const f = TestBed.createComponent(HomeDashboardComponent);
    await f.whenStable();
    f.detectChanges();
    expect(f.nativeElement.textContent).toContain('Updates could not load');
    expect(f.nativeElement.querySelector('a[href="/carpool"]')).not.toBeNull();
    expect(f.nativeElement.querySelector('a[href="/community"]')).not.toBeNull();
  });
});
