import { registerLocaleData } from '@angular/common';
import localeRu from '@angular/common/locales/ru';
import { bootstrapApplication } from '@angular/platform-browser';
import { provideZoneChangeDetection } from '@angular/core';
import { provideHttpClient } from '@angular/common/http';
import { AppComponent } from './app/app.component';

registerLocaleData(localeRu);

bootstrapApplication(AppComponent, {
  providers: [provideHttpClient(), provideZoneChangeDetection()]
}).catch((error: unknown) => console.error(error));

