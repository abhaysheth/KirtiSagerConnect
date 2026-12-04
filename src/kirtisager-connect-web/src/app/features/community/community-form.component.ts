import { Component, OnInit, OnDestroy, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { firstValueFrom } from 'rxjs';
import {
  CommunityService,
  Post,
  PostInput,
  postTypes,
  errorMessage,
  requestId,
} from './community.service';
@Component({
  standalone: true,
  imports: [FormsModule, RouterLink, MatButtonModule],
  templateUrl: './community-form.html',
  styleUrl: './community.scss',
})
export class CommunityFormComponent implements OnInit, OnDestroy {
  private api = inject(CommunityService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  types = postTypes;
  post = signal<Post | null>(null);
  loading = signal(true);
  busy = signal(false);
  error = signal('');
  notice = signal('');
  input: PostInput = {
    postType: 'GeneralDiscussion',
    title: '',
    description: '',
    contactPreference: 'None',
    clientRequestId: requestId(),
  };
  photos = signal<{ file: File; url: string; key: string }[]>([]);
  private submitted: PostInput | null = null;
  private destroyed = false;
  async ngOnInit() {
    try {
      const id = this.route.snapshot.paramMap.get('id');
      if (id) {
        const p = await firstValueFrom(this.api.detail(id));
        if (!p.isOwner || p.status !== 'Active')
          throw Error('Only your active posts can be edited.');
        this.post.set(p);
        this.input = {
          ...this.input,
          postType: p.postType,
          title: p.title,
          description: p.description,
          contactPreference: p.contactPreference,
          concurrencyVersion: p.concurrencyVersion,
        };
      }
    } catch (e: any) {
      this.error.set(e.error ? errorMessage(e) : e.message);
    } finally {
      this.loading.set(false);
    }
  }
  ngOnDestroy() {
    this.destroyed = true;
    this.photos().forEach((p) => URL.revokeObjectURL(p.url));
  }
  valid() {
    return (
      this.input.title.trim().length > 0 &&
      this.input.title.length <= 120 &&
      this.input.description.trim().length > 0 &&
      this.input.description.length <= 3000
    );
  }
  select(event: Event) {
    const el = event.target as HTMLInputElement;
    const files = Array.from(el.files ?? []);
    el.value = '';
    this.error.set('');
    if (files.length + this.photos().length + (this.post()?.images.length ?? 0) > 3) {
      this.error.set('Choose up to three photos in total.');
      return;
    }
    if (
      files.some(
        (f) =>
          !['image/jpeg', 'image/png', 'image/webp'].includes(f.type) ||
          f.size === 0 ||
          f.size > 5 * 1024 * 1024,
      )
    ) {
      this.error.set(
        'Choose JPEG, PNG or WebP photos up to 5 MB each. Convert iPhone HEIC photos to JPEG first.',
      );
      return;
    }
    this.photos.update((p) => [
      ...p,
      ...files.map((file) => ({ file, url: URL.createObjectURL(file), key: requestId() })),
    ]);
  }
  removeSelection(i: number) {
    const p = [...this.photos()];
    URL.revokeObjectURL(p[i].url);
    p.splice(i, 1);
    this.photos.set(p);
  }
  move(i: number) {
    const p = [...this.photos()];
    [p[i - 1], p[i]] = [p[i], p[i - 1]];
    this.photos.set(p);
  }
  async removeSaved(id: string) {
    const p = this.post();
    if (!p || !window.confirm('Remove this photo?')) return;
    await this.photoAction(() => firstValueFrom(this.api.remove(p, id)));
  }
  async cover(id: string) {
    const p = this.post();
    if (!p) return;
    await this.photoAction(() =>
      firstValueFrom(
        this.api.reorder(p, [id, ...p.images.filter((i) => i.id !== id).map((i) => i.id)]),
      ),
    );
  }
  private async photoAction(fn: () => Promise<Post>) {
    this.busy.set(true);
    this.error.set('');
    try {
      const p = await fn();
      this.post.set(p);
      this.input.concurrencyVersion = p.concurrencyVersion;
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }
  async save() {
    if (!this.valid() || this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    try {
      if (
        !this.post() &&
        this.submitted &&
        JSON.stringify(this.submitted) !== JSON.stringify(this.input)
      )
        throw Error(
          'A previous publish may have succeeded. Restore the original content and retry to recover that post.',
        );
      if (!this.post()) this.submitted = { ...this.input };
      let p = await firstValueFrom(this.api.save(this.input, this.post()?.id));
      this.post.set(p);
      this.input.concurrencyVersion = p.concurrencyVersion;
      this.notice.set('Your post is published. Saving selected photos…');
      while (this.photos().length && !this.destroyed) {
        const photo = this.photos()[0];
        p = await firstValueFrom(this.api.upload(p, photo.file, photo.key));
        this.post.set(p);
        this.input.concurrencyVersion = p.concurrencyVersion;
        this.removeSelection(0);
      }
      if (!this.destroyed) await this.router.navigate(['/community', p.id]);
    } catch (e: any) {
      this.error.set(
        (this.post() ? 'Your post is saved. ' : '') +
          (e.error ? errorMessage(e) : (e.message ?? 'Please retry.')) +
          (this.photos().length ? ' Remaining photos are kept here for retry.' : ''),
      );
    } finally {
      this.busy.set(false);
      this.notice.set('');
    }
  }
}
