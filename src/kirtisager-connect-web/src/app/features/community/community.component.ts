import { Component, OnInit, OnDestroy, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { firstValueFrom, Subscription } from 'rxjs';
import {
  CommunityService,
  Post,
  Comment,
  Page,
  PostStatus,
  postTypes,
  typeLabel,
  canResolve,
  errorMessage,
  requestId,
  reportReasons,
} from './community.service';
import { CommunityCommentComponent } from './community-comment.component';
@Component({
  standalone: true,
  imports: [DatePipe, FormsModule, RouterLink, MatButtonModule, CommunityCommentComponent],
  templateUrl: './community.html',
  styleUrl: './community.scss',
})
export class CommunityComponent implements OnInit, OnDestroy {
  private api = inject(CommunityService);
  private route = inject(ActivatedRoute);
  private subs = new Subscription();
  private request?: Subscription;
  mode = this.route.snapshot.data['mode'] as string;
  rows = signal<Post[]>([]);
  post = signal<Post | null>(null);
  loading = signal(true);
  busy = signal(false);
  error = signal('');
  notice = signal('');
  total = signal(0);
  page = 1;
  filters: Record<string, string | number> = { q: '', filter: 'all', status: '' };
  types = postTypes;
  typeLabel = typeLabel;
  canResolve = canResolve;
  comments = signal<Page<Comment>>({ items: [], total: 0, page: 1, pageSize: 20 });
  replies = signal<Record<string, Page<Comment>>>({});
  commentsLoading = signal(false);
  commentText = '';
  replyTo = signal<Comment | null>(null);
  editing = signal<Comment | null>(null);
  commentKey = requestId();
  private commentSignature = '';
  photo = signal(0);
  reportTarget = signal<{ commentId?: string } | null>(null);
  reportReason = 'Harassment';
  reportText = '';
  reasons = reportReasons;
  ngOnInit() {
    this.subs.add(this.route.paramMap.subscribe(() => this.load()));
  }
  ngOnDestroy() {
    this.subs.unsubscribe();
    this.request?.unsubscribe();
  }
  initials(name: string) {
    return name
      .trim()
      .split(/\s+/)
      .slice(0, 2)
      .map((s) => s[0])
      .join('')
      .toUpperCase();
  }
  age(date: string) {
    const days = Math.max(0, Math.floor((Date.now() - Date.parse(date)) / 86400000));
    return days === 0 ? 'Today' : days === 1 ? 'Yesterday' : days + ' days ago';
  }
  load(page = 1) {
    this.page = page;
    this.error.set('');
    this.loading.set(true);
    this.request?.unsubscribe();
    const id = this.route.snapshot.paramMap.get('id');
    if (this.mode === 'detail' && id)
      this.request = this.api.detail(id).subscribe({
        next: (p) => {
          this.post.set(p);
          this.photo.set(0);
          this.loading.set(false);
          void this.loadComments();
        },
        error: (e) => this.failed(e),
      });
    else
      this.request = this.api.browse({ ...this.filters, page }, this.mode === 'mine').subscribe({
        next: (p) => {
          this.rows.set(p.items);
          this.total.set(p.total);
          this.loading.set(false);
        },
        error: (e) => this.failed(e),
      });
  }
  failed(e: any) {
    this.error.set(errorMessage(e));
    this.loading.set(false);
  }
  async loadComments(page = 1, parent?: string) {
    const p = this.post();
    if (!p) return;
    this.commentsLoading.set(true);
    try {
      const result = await firstValueFrom(this.api.comments(p.id, page, parent));
      if (parent) this.replies.update((x) => ({ ...x, [parent]: result }));
      else this.comments.set(result);
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.commentsLoading.set(false);
    }
  }
  async status(p: Post, status: PostStatus) {
    if (
      !window.confirm(
        (status === 'Active' ? 'Reopen' : status === 'Resolved' ? 'Resolve' : 'Archive') +
          ' this post?',
      )
    )
      return;
    await this.action(async () => {
      const result = await firstValueFrom(this.api.status(p, status));
      if (this.mode === 'detail') this.post.set(result);
      else this.load(this.page);
    });
  }
  async like(p: Post) {
    await this.action(async () => {
      const result = await firstValueFrom(this.api.like(p));
      if (this.mode === 'detail') this.post.set({ ...p, ...result });
      else this.rows.update((rows) => rows.map((x) => (x.id === p.id ? { ...x, ...result } : x)));
    });
  }
  private async action(fn: () => Promise<void>) {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    try {
      await fn();
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }
  startReply(c: Comment) {
    this.editing.set(null);
    this.replyTo.set(c);
    this.commentText = '';
    this.focusComposer();
  }
  startEdit(c: Comment) {
    this.replyTo.set(null);
    this.editing.set(c);
    this.commentText = c.content ?? '';
    this.focusComposer();
  }
  private focusComposer() {
    setTimeout(() => document.getElementById('community-comment')?.focus());
  }
  cancelComment() {
    this.replyTo.set(null);
    this.editing.set(null);
    this.commentText = '';
    this.commentKey = requestId();
    this.commentSignature = '';
  }
  async submitComment() {
    const p = this.post();
    if (!p || !this.commentText.trim()) return;
    const signature = JSON.stringify([this.replyTo()?.id ?? null, this.commentText.trim()]);
    if (this.commentSignature && this.commentSignature !== signature) {
      this.error.set('Retry the original comment or cancel before writing a different one.');
      return;
    }
    this.commentSignature = signature;
    await this.action(async () => {
      const edit = this.editing();
      const result = await firstValueFrom(
        edit
          ? this.api.editComment(p.id, edit, this.commentText)
          : this.api.comment(p.id, this.commentText, this.replyTo()?.id ?? null, this.commentKey),
      );
      this.cancelComment();
      await this.loadComments(this.comments().page);
      if (result.parentCommentId) await this.loadComments(1, result.parentCommentId);
      this.post.set(await firstValueFrom(this.api.detail(p.id)));
    });
  }
  async archiveComment(c: Comment) {
    const p = this.post();
    if (!p || !window.confirm('Remove your comment? Replies will remain.')) return;
    await this.action(async () => {
      await firstValueFrom(this.api.archiveComment(p.id, c));
      await this.loadComments(this.comments().page);
      if (c.parentCommentId) await this.loadComments(1, c.parentCommentId);
      this.post.set(await firstValueFrom(this.api.detail(p.id)));
    });
  }
  openReport(comment?: Comment) {
    this.reportTarget.set(comment ? { commentId: comment.id } : {});
    this.reportText = '';
    this.reportReason = 'Harassment';
    this.notice.set('');
  }
  async report() {
    const p = this.post(),
      target = this.reportTarget();
    if (!p || !target) return;
    await this.action(async () => {
      const result = await firstValueFrom(
        this.api.report(p.id, this.reportReason, this.reportText, target.commentId),
      );
      this.notice.set(result.message);
      this.reportTarget.set(null);
    });
  }
  whatsapp(p: Post) {
    return (
      'https://wa.me/' +
      (p.contactNumber ?? '').replace(/[^0-9]/g, '') +
      '?text=' +
      encodeURIComponent('About your Community post: ' + p.title)
    );
  }
}
