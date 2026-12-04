import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of, throwError, Subject } from 'rxjs';
import { CommunityService, Post, Comment, canResolve } from './community.service';
import { CommunityFormComponent } from './community-form.component';
import { CommunityComponent } from './community.component';
import { CommunityCommentComponent } from './community-comment.component';
const post: Post = {
  id: 'one',
  postType: 'AskCommunity',
  title: 'A question',
  description: 'Can someone help?',
  contactPreference: 'None',
  contactNumber: null,
  status: 'Active',
  authorName: 'Test Resident',
  isOwner: true,
  createdAt: '2026-12-04T00:00:00Z',
  updatedAt: '2026-12-04T00:00:00Z',
  resolvedAt: null,
  archivedAt: null,
  concurrencyVersion: 'v1',
  likeCount: 0,
  likedByMe: false,
  commentCount: 0,
  images: [],
};
const comment: Comment = {
  id: 'comment',
  parentCommentId: null,
  content: 'A comment',
  authorName: 'Test Resident',
  isOwner: true,
  isArchived: false,
  createdAt: post.createdAt,
  updatedAt: post.createdAt,
  concurrencyVersion: 'v1',
  replyCount: 0,
};
const empty = { items: [], total: 0, page: 1, pageSize: 20 };
function form(api: Partial<CommunityService> = {}) {
  TestBed.configureTestingModule({
    imports: [CommunityFormComponent],
    providers: [
      provideRouter([]),
      { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({}) } } },
      { provide: CommunityService, useValue: api },
    ],
  });
  return TestBed.createComponent(CommunityFormComponent);
}
function view(api: Partial<CommunityService> = {}, mode = 'detail') {
  const params = convertToParamMap(mode === 'detail' ? { id: 'one' } : {});
  TestBed.configureTestingModule({
    imports: [CommunityComponent],
    providers: [
      provideRouter([]),
      {
        provide: ActivatedRoute,
        useValue: { snapshot: { data: { mode }, paramMap: params }, paramMap: of(params) },
      },
      {
        provide: CommunityService,
        useValue: {
          detail: () => of(post),
          comments: () => of(empty),
          browse: () => of({ ...empty, items: [post], total: 1 }),
          ...api,
        },
      },
    ],
  });
  return TestBed.createComponent(CommunityComponent);
}
describe('Community form', () => {
  it('keeps contacts private by default, validates whitespace and allows every type', async () => {
    const f = form();
    f.detectChanges();
    await f.whenStable();
    const c = f.componentInstance;
    expect(c.input.contactPreference).toBe('None');
    c.input.title = ' ';
    c.input.description = 'Description';
    expect(c.valid()).toBe(false);
    for (const t of c.types) {
      c.input.postType = t.value as any;
      c.input.title = 'Title';
      expect(c.valid()).toBe(true);
    }
    expect(f.nativeElement.querySelectorAll('[name=postType] option').length).toBe(6);
  });
  it('previews, removes and bounds images with HEIC guidance', () => {
    const f = form();
    const c = f.componentInstance;
    vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:photo');
    const revoke = vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => {});
    const photo = new File(['a'], 'a.png', { type: 'image/png' });
    c.select({ target: { files: [photo], value: '' } } as unknown as Event);
    expect(c.photos()).toHaveLength(1);
    c.select({ target: { files: [photo, photo, photo], value: '' } } as unknown as Event);
    expect(c.error()).toContain('three');
    c.removeSelection(0);
    expect(revoke).toHaveBeenCalledWith('blob:photo');
    c.select({
      target: { files: [new File(['x'], 'x.heic', { type: 'image/heic' })], value: '' },
    } as unknown as Event);
    expect(c.error()).toContain('HEIC');
  });
  it('reuses the publish key after an uncertain network response', async () => {
    const save = vi
      .fn()
      .mockReturnValue(throwError(() => ({ error: { detail: 'Network failure' } })));
    const f = form({ save });
    const c = f.componentInstance;
    c.input.title = 'Question';
    c.input.description = 'Details';
    await c.save();
    const key = save.mock.calls[0][0].clientRequestId;
    await c.save();
    expect(save.mock.calls[1][0].clientRequestId).toBe(key);
    c.input.title = 'Changed';
    await c.save();
    expect(save).toHaveBeenCalledTimes(2);
    expect(c.error()).toContain('previous publish');
  });
});
describe('Community interaction', () => {
  it('renders private contacts and plain-text descriptions safely', async () => {
    const f = view({ detail: () => of({ ...post, description: '<script>alert(1)</script>' }) });
    f.detectChanges();
    await f.whenStable();
    expect(f.nativeElement.querySelector('script')).toBe(null);
    expect(f.nativeElement.textContent).toContain('<script>');
    expect(f.nativeElement.querySelector('a[href^="tel:"]')).toBe(null);
  });
  it('loads filtered feeds and handles errors without clearing filters', async () => {
    const browse = vi
      .fn()
      .mockReturnValue(throwError(() => ({ error: { detail: 'Unavailable' } })));
    const f = view({ browse }, 'list');
    f.detectChanges();
    await f.whenStable();
    expect(f.nativeElement.textContent).toContain('Unavailable');
    f.componentInstance.filters = { q: 'keys', filter: 'lost-found', status: 'Active' };
    browse.mockReturnValue(of({ ...empty, items: [post], total: 1 }));
    f.componentInstance.load(2);
    expect(browse).toHaveBeenLastCalledWith(
      { q: 'keys', filter: 'lost-found', status: 'Active', page: 2 },
      false,
    );
  });
  it('shows a loading state while fetching', () => {
    const pending = new Subject<any>();
    const f = view({ detail: () => pending });
    f.detectChanges();
    expect(f.nativeElement.textContent).toContain('Loading Community');
  });
  it('likes/unlikes and confirms resolution', async () => {
    const like = vi.fn().mockReturnValue(of({ likeCount: 1, likedByMe: true }));
    const status = vi.fn().mockReturnValue(of({ ...post, status: 'Resolved' }));
    const f = view({ like, status });
    f.detectChanges();
    await f.whenStable();
    const c = f.componentInstance;
    await c.like(post);
    expect(c.post()?.likedByMe).toBe(true);
    like.mockReturnValue(of({ likeCount: 0, likedByMe: false }));
    await c.like(c.post()!);
    expect(like.mock.lastCall?.[0].likedByMe).toBe(true);
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false);
    await c.status(post, 'Resolved');
    expect(status).not.toHaveBeenCalled();
    confirm.mockReturnValue(true);
    await c.status(post, 'Resolved');
    expect(c.post()?.status).toBe('Resolved');
    expect(canResolve({ ...post, postType: 'Suggestion' })).toBe(false);
  });
  it('submits one-level replies and keeps a retry identifier on failure', async () => {
    const submit = vi.fn().mockReturnValue(throwError(() => ({ error: { detail: 'Retry' } })));
    const f = view({ comment: submit });
    f.detectChanges();
    await f.whenStable();
    const c = f.componentInstance;
    c.startReply(comment);
    c.commentText = 'A reply';
    await c.submitComment();
    const key = submit.mock.calls[0][3];
    await c.submitComment();
    expect(submit.mock.lastCall).toEqual(['one', 'A reply', 'comment', key]);
    submit.mockReturnValue(of({ ...comment, parentCommentId: 'comment' }));
    await c.submitComment();
    expect(c.commentText).toBe('');
    expect(c.replyTo()).toBe(null);
  });
  it('submits reports privately and displays the acknowledgement', async () => {
    const report = vi.fn().mockReturnValue(of({ id: 'report', message: 'Received privately' }));
    const f = view({ report });
    f.detectChanges();
    await f.whenStable();
    const c = f.componentInstance;
    c.openReport(comment);
    c.reportReason = 'Privacy';
    c.reportText = 'Please review';
    await c.report();
    expect(report).toHaveBeenCalledWith('one', 'Privacy', 'Please review', 'comment');
    expect(c.notice()).toBe('Received privately');
    expect(c.reportTarget()).toBe(null);
  });
  it('preserves removed-comment placeholders and hides reply-to-reply controls', () => {
    TestBed.configureTestingModule({ imports: [CommunityCommentComponent] });
    const f = TestBed.createComponent(CommunityCommentComponent);
    f.componentRef.setInput('item', {
      ...comment,
      isArchived: true,
      content: null,
      authorName: null,
    });
    f.componentRef.setInput('active', true);
    f.detectChanges();
    expect(f.nativeElement.textContent).toContain('This comment was removed');
    expect(f.nativeElement.querySelector('button')).toBe(null);
    f.componentRef.setInput('item', { ...comment, parentCommentId: 'parent' });
    f.detectChanges();
    expect(f.nativeElement.textContent).not.toContain('Reply');
  });
});
