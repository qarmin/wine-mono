/**
 * \file
 * these are based on bob smith's csharp routines 
 *
 * Author:
 *	Mono Project (http://www.mono-project.com)
 *	Ludovic Henry (ludovic@xamarin.com)
 *
 * Copyright 2001-2003 Ximian, Inc (http://www.ximian.com)
 * Copyright 2004-2009 Novell, Inc (http://www.novell.com)
 * Copyright 2015 Xamarin, Inc (https://www.xamarin.com)
 * Licensed under the MIT license. See LICENSE file in the project root for full license information.
 */

//
// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
//
// Files:
//  - src/classlibnative/float/floatnative.cpp
//  - src/pal/src/cruntime/floatnative.cpp
//
// Ported from C++ to C and adjusted to Mono runtime

#define __USE_ISOC99

#include <math.h>
#include <string.h>

#include "number-ms.h"
#include "utils/mono-compiler.h"
#include "utils/mono-math.h"
#include "icalls.h"
#include "icall-decl.h"

gdouble
ves_icall_System_Math_Floor (gdouble x)
{
	return floor(x);
}

gdouble
ves_icall_System_Math_Round (gdouble x)
{
	return mono_round_to_even (x);
}

gdouble
ves_icall_System_Math_FMod (gdouble x, gdouble y)
{
	return fmod (x, y);
}

gdouble
ves_icall_System_Math_ModF (gdouble x, gdouble *d)
{
	return modf (x, d);
}

#if defined (HOST_WIN32) && defined (__i386__) && defined (__GNUC__)
/* The Framework JIT emits fsin/fcos on x86: results differ from the CRT in the last digit, out-of-range arguments are returned unchanged */
#define MONO_X87_SINCOS 1
#endif

#ifdef MONO_X87_SINCOS
/* The Framework's clr.dll (x86 DoubleToNumber) generates the digits of a double with x87 extended precision arithmetic: value * 10^n with n from a log10 estimate (power of ten constants of two 80-bit tables), rounded to an 18 digit integer. Its last digit is not exact (about 2% of random doubles print one unit higher in the 17th digit), so the result is reproduced here bit for bit. Tables copied from the clr.dll constants. */
static const unsigned char x87_pow10_lo [16][10] = {
	{0x0c,0x83,0xc6,0x04,0xe9,0x70,0xef,0xf0,0xff,0x90},
	{0x00,0x00,0x00,0x00,0x00,0x00,0x00,0xa0,0x02,0x40},
	{0x00,0x00,0x00,0x00,0x00,0x00,0x00,0xc8,0x05,0x40},
	{0x00,0x00,0x00,0x00,0x00,0x00,0x00,0xfa,0x08,0x40},
	{0x00,0x00,0x00,0x00,0x00,0x00,0x40,0x9c,0x0c,0x40},
	{0x00,0x00,0x00,0x00,0x00,0x00,0x50,0xc3,0x0f,0x40},
	{0x00,0x00,0x00,0x00,0x00,0x00,0x24,0xf4,0x12,0x40},
	{0x00,0x00,0x00,0x00,0x00,0x80,0x96,0x98,0x16,0x40},
	{0x00,0x00,0x00,0x00,0x00,0x20,0xbc,0xbe,0x19,0x40},
	{0x00,0x00,0x00,0x00,0x00,0x28,0x6b,0xee,0x1c,0x40},
	{0x00,0x00,0x00,0x00,0x00,0xf9,0x02,0x95,0x20,0x40},
	{0x00,0x00,0x00,0x00,0x40,0xb7,0x43,0xba,0x23,0x40},
	{0x00,0x00,0x00,0x00,0x10,0xa5,0xd4,0xe8,0x26,0x40},
	{0x00,0x00,0x00,0x00,0x2a,0xe7,0x84,0x91,0x2a,0x40},
	{0x00,0x00,0x00,0x80,0xf4,0x20,0xe6,0xb5,0x2d,0x40},
	{0x00,0x00,0x00,0xa0,0x31,0xa9,0x5f,0xe3,0x30,0x40},
};

static const unsigned char x87_pow10_hi [22][10] = {
	{0x00,0x00,0x00,0xa0,0x31,0xa9,0x5f,0xe3,0x30,0x40},
	{0x00,0x00,0x00,0x04,0xbf,0xc9,0x1b,0x8e,0x34,0x40},
	{0x9e,0xb5,0x70,0x2b,0xa8,0xad,0xc5,0x9d,0x69,0x40},
	{0xd7,0x95,0x43,0x0e,0x05,0x8d,0x29,0xaf,0x9e,0x40},
	{0xd5,0xa6,0xcf,0xff,0x49,0x1f,0x78,0xc2,0xd3,0x40},
	{0xfc,0xf7,0xda,0x87,0x8f,0x7a,0xe7,0xd7,0x08,0x41},
	{0xa3,0x14,0x9b,0xc5,0x16,0xab,0xb3,0xef,0x3d,0x41},
	{0x9e,0x32,0x23,0x99,0xc0,0xad,0x0f,0x85,0x73,0x41},
	{0xe0,0x8c,0xe9,0x80,0xc9,0x47,0xba,0x93,0xa8,0x41},
	{0xe7,0xa6,0xd3,0xa8,0xc5,0xb9,0x02,0xa4,0xdd,0x41},
	{0xaa,0x17,0xe6,0x7f,0x2b,0xa1,0x16,0xb6,0x12,0x42},
	{0x93,0xbf,0x9b,0x85,0x91,0xa2,0x28,0xca,0x47,0x42},
	{0x6b,0x55,0x27,0x39,0x8d,0xf7,0x70,0xe0,0x7c,0x42},
	{0x46,0x61,0x82,0x37,0x35,0x0c,0x2e,0xf9,0xb1,0x42},
	{0x30,0xc9,0x3c,0xe3,0xff,0x96,0x52,0x8a,0xe7,0x42},
	{0x66,0x17,0xbf,0xd6,0xf3,0xa6,0x91,0x99,0x1c,0x43},
	{0x8e,0xde,0xf9,0x9d,0xfb,0xeb,0x7e,0xaa,0x51,0x43},
	{0x82,0xbc,0x9d,0xa7,0x4a,0xd1,0x49,0xbd,0x86,0x43},
	{0x8c,0x2f,0x6a,0x5c,0x19,0xfc,0x26,0xd2,0xbb,0x43},
	{0xfd,0x83,0x7c,0x24,0x20,0xdf,0x50,0xe9,0xf0,0x43},
	{0x76,0xe3,0xcc,0xf2,0x29,0x2f,0x84,0x81,0x26,0x44},
	{0xe6,0xe4,0x8e,0x55,0x57,0xc2,0xca,0x8f,0x5b,0x44},
};

gboolean
mono_double_to_digits18 (gdouble value, gint64 *digits, gint32 *scale)
{
	unsigned short cw_save, cw_ext = 0x137f;
	long double x = value, t;
	gint64 r;
	int e2, n, a;

	e2 = ((unsigned short *)&x) [4] & 0x7fff;
	if (e2 == 0 || e2 == 0x7fff)
		return FALSE;
	n = -(((e2 - 0x4038) * 0x4d10 + 0xffff) >> 16);

	__asm__ volatile ("fnstcw %0\n\tfldcw %1" : "=m" (cw_save) : "m" (cw_ext));
	a = n < 0 ? -n : n;
	if ((a & 15) && (a >> 4) < 22) {
		memcpy (&t, x87_pow10_lo [a & 15], 10);
		x = n > 0 ? x * t : x / t;
	}
	if ((a >> 4) > 0 && (a >> 4) < 22) {
		memcpy (&t, x87_pow10_hi [a >> 4], 10);
		x = n > 0 ? x * t : x / t;
	}
	__asm__ volatile ("fistpll %0" : "=m" (r) : "t" (x) : "st");
	__asm__ volatile ("fldcw %0" : : "m" (cw_save));

	*digits = r;
	*scale = 18 - n;
	return r > 0 && r < 1000000000000000000LL;
}
#else
gboolean
mono_double_to_digits18 (gdouble value, gint64 *digits, gint32 *scale)
{
	return FALSE;
}
#endif

gdouble 
ves_icall_System_Math_Sin (gdouble x)
{
#ifdef MONO_X87_SINCOS
	double r;
	__asm__ ("fsin" : "=t" (r) : "0" (x));
	return r;
#else
	return sin (x);
#endif
}

gdouble 
ves_icall_System_Math_Cos (gdouble x)
{
#ifdef MONO_X87_SINCOS
	double r;
	__asm__ ("fcos" : "=t" (r) : "0" (x));
	return r;
#else
	return cos (x);
#endif
}

gdouble 
ves_icall_System_Math_Cbrt (gdouble x)
{
	return cbrt (x);
}

gdouble 
ves_icall_System_Math_Tan (gdouble x)
{
#ifdef MONO_X87_SINCOS
	if (fabs (x) >= 9223372036854775808.0 || x - x != 0)
		return NAN;
	{
		double r;
		__asm__ ("fptan\n\tfstp %%st(0)" : "=t" (r) : "0" (x));
		return r;
	}
#else
	return tan (x);
#endif
}

gdouble 
ves_icall_System_Math_Sinh (gdouble x)
{
	return sinh (x);
}

gdouble 
ves_icall_System_Math_Cosh (gdouble x)
{
	return cosh (x);
}

gdouble 
ves_icall_System_Math_Tanh (gdouble x)
{
	return tanh (x);
}

gdouble 
ves_icall_System_Math_Acos (gdouble x)
{
	return acos (x);
}

gdouble
ves_icall_System_Math_Acosh (gdouble x)
{
	return acosh (x);
}

gdouble 
ves_icall_System_Math_Asin (gdouble x)
{
	return asin (x);
}

gdouble 
ves_icall_System_Math_Asinh (gdouble x)
{
	return asinh (x);
}

gdouble 
ves_icall_System_Math_Atan (gdouble x)
{
#ifdef MONO_X87_SINCOS
	double r;
	__asm__ ("fld1\n\tfpatan" : "=t" (r) : "0" (x) : "st(1)");
	return r;
#else
	return atan (x);
#endif
}

gdouble 
ves_icall_System_Math_Atan2 (gdouble y, gdouble x)
{
	/* The .NET Framework (MSVC CRT) returns NaN when both arguments are infinite. */
	if (isinf (x) && isinf (y))
		return NAN;
#ifdef MONO_X87_SINCOS
	{
		double r;
		__asm__ ("fpatan" : "=t" (r) : "0" (x), "u" (y) : "st(1)");
		return r;
	}
#else
	return atan2 (y, x);
#endif
}

gdouble 
ves_icall_System_Math_Atanh (gdouble x)
{
	return atanh (x);
}

gdouble 
ves_icall_System_Math_Exp (gdouble x)
{
	return exp (x);
}

gdouble 
ves_icall_System_Math_Log (gdouble x)
{
	return log (x);
}

gdouble 
ves_icall_System_Math_Log10 (gdouble x)
{
	return log10 (x);
}

gdouble 
ves_icall_System_Math_Pow (gdouble x, gdouble y)
{
	/* The .NET Framework CLR returns NaN where the C library returns 1: NaN operands and (-1)^(+-Infinity) */
	if (isnan (x) || isnan (y) || (x == -1.0 && isinf (y)))
		return NAN;
	return pow (x, y);
}

gdouble 
ves_icall_System_Math_Sqrt (gdouble x)
{
	return sqrt (x);
}

gdouble
ves_icall_System_Math_Abs_double (gdouble v)
{
	return fabs (v);
}

float
ves_icall_System_Math_Abs_single (float v)
{
	return fabsf (v);
}

gdouble
ves_icall_System_Math_Ceiling (gdouble v)
{
	return ceil (v);
}


float
ves_icall_System_MathF_Acos (float x)
{
	return acosf (x);
}

float
ves_icall_System_MathF_Acosh (float x)
{
	return acoshf (x);
}

float
ves_icall_System_MathF_Asin (float x)
{
	return asinf (x);
}

float
ves_icall_System_MathF_Asinh  (float x)
{
	return asinhf (x);
}

float
ves_icall_System_MathF_Atan  (float x)
{
	return atan (x);
}

float
ves_icall_System_MathF_Atan2 (float x, float y)
{
	return atan2f (x, y);
}

float
ves_icall_System_MathF_Atanh (float x)
{
	return atanhf (x);
}

float
ves_icall_System_MathF_Cbrt (float x)
{
	return cbrtf (x);
}

float
ves_icall_System_MathF_Ceiling (float x)
{
	return ceilf(x);
}

float
ves_icall_System_MathF_Cos (float x)
{
	return cosf (x);
}

float
ves_icall_System_MathF_Cosh (float x)
{
	return coshf (x);
}

float
ves_icall_System_MathF_Exp (float x)
{
	return expf (x);
}

float
ves_icall_System_MathF_Floor (float x)
{
	return floorf (x);
}

float
ves_icall_System_MathF_Log (float x)
{
	return logf (x);
}

float
ves_icall_System_MathF_Log10 (float x)
{
	return log10f (x);
}

float
ves_icall_System_MathF_Pow (float x, float y)
{
	return powf (x, y);
}

float
ves_icall_System_MathF_Sin (float x)
{
	return sinf (x);
}

float
ves_icall_System_MathF_Sinh (float x)
{
	return sinh (x);
}

float
ves_icall_System_MathF_Sqrt (float x)
{
	return sqrtf (x);
}

float
ves_icall_System_MathF_Tan (float x)
{
	return tanf (x);
}

float
ves_icall_System_MathF_Tanh (float x)
{
	return tanh (x);
}

float
ves_icall_System_MathF_FMod (float x, float y)
{
	return fmodf (x, y);
}

float
ves_icall_System_MathF_ModF (float x, float *d)
{
	return modff (x, d);
}

