import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { of } from 'rxjs';

import { Login } from './login';
import { AuthService, LoginResponse } from '../../services/auth';

describe('Login', () => {
  let component: Login;
  let fixture: ComponentFixture<Login>;
  let authService: {
    login: ReturnType<typeof vi.fn>;
    logout: ReturnType<typeof vi.fn>;
  };
  let router: {
    navigate: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    authService = {
      login: vi.fn(),
      logout: vi.fn()
    };
    router = {
      navigate: vi.fn()
    };

    await TestBed.configureTestingModule({
      imports: [Login],
      providers: [
        {
          provide: AuthService,
          useValue: authService
        },
        {
          provide: Router,
          useValue: router
        }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(Login);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create with empty login fields', () => {
    expect(component).toBeTruthy();
    expect(component.email).toBe('');
    expect(component.password).toBe('');
    expect(component.errorMessage).toBe('');
  });

  it('should clear a previous error and submit the login credentials', () => {
    authService.login.mockReturnValue(of({
      token: 'test-token',
      email: 'manager@example.com',
      role: 'Manager'
    } as LoginResponse));

    component.email = 'manager@example.com';
    component.password = 'Password123';
    component.errorMessage = 'Invalid email or password.';

    component.login();

    expect(component.errorMessage).toBe('');
    expect(authService.login).toHaveBeenCalledWith({
      email: 'manager@example.com',
      password: 'Password123'
    });
  });
});
