import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Listing, priceLabel, typeLabel } from './marketplace.service';
@Component({
 selector:'app-marketplace-card',standalone:true,imports:[RouterLink],
 template:`
 <a class="listing-card" [routerLink]="['/marketplace',item().id]">
   @if(item().images.length) {<img [src]="item().images[0].url" [alt]="item().title" loading="lazy">}
   @else {<div class="placeholder" aria-label="No photograph">No photo</div>}
   <div class="card-content"><span class="muted">{{typeLabel(item().listingType)}}</span>
   <h2>{{item().title}}</h2><strong class="price">{{priceLabel(item())}}</strong>
   <div class="badges">
     @if(item().status==='Reserved'){<span class="badge">Reserved</span>}
     @if(item().itemCondition){<span>{{item().itemCondition==='LikeNew'?'Like New':item().itemCondition}}</span>}
     @if(item().isNegotiable){<span>Negotiable</span>}
   </div><small class="muted">{{age()}}</small></div>
 </a>`,
 styleUrl:'./marketplace.scss'
})
export class MarketplaceCardComponent {
 item=input.required<Listing>(); priceLabel=priceLabel;typeLabel=typeLabel;
 age() {const days=Math.max(0,Math.floor((Date.now()-new Date(this.item().publishedAt).getTime())/86400000));return days===0?'Published today':days===1?'1 day ago':days+' days ago';}
}
