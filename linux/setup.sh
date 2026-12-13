# Prepares a Linux system to run Build-Extension.ps1 and Update-Engines.ps1.
#
# Not a script to run: Build-Extension.sh and Update-Engines.sh source it. They turn GNU-style
# options into PowerShell parameters (fp_normalize_arguments), show the help without preparing
# anything (fp_show_help), and otherwise call fp_prepare. fp_prepare:
#
#   1. checks that the system is x86_64 Linux with glibc, as the engines do (DepotDownloader,
#      which downloads the server SDK, has no build for Alpine and other musl systems);
#   2. installs git through the distribution's package manager when it is missing: apt-get
#      (Debian, Ubuntu), dnf and yum (Fedora, RHEL, Rocky, Alma), zypper (openSUSE) and pacman
#      (Arch). It runs as root, or through sudo;
#   3. downloads the engines (the git submodule) when they are missing;
#   4. sources linux/bootstrap.sh of the engines, which installs through the same package
#      managers what pwsh and .NET need (curl, tar, gzip, the CA certificates, ICU, OpenSSL,
#      zlib, libstdc++, libgcc), and finds or downloads a pwsh on .NET 11 into
#      sdk/tools/linux-x64/pwsh.
#
# Nothing is installed when nothing is missing. It leaves the path of pwsh in FERRITE_PWSH.
# FP_ROOT must be the project folder.
#
# Kept as plain bash with the tools every distribution has (grep, sed, awk): it runs before
# anything else is there, and before the engines are.

# The folder of the engines, the git submodule, relative to the project folder.
FP_ENGINES_RELATIVE='external/rust-ferrite-port'

# Prints a progress message in cyan.
# Arguments:
#   The words of the message.
# Outputs:
#   The message, on standard output.
fp_info() {
    printf '\033[36m%s\033[0m\n' "$*"
}

# Prints an error in red and stops the script.
# Arguments:
#   The words of the message.
# Outputs:
#   The message, on standard error.
# Returns:
#   Never: exits with status 1.
fp_fail() {
    printf '\033[31m%s\033[0m\n' "$*" >&2
    exit 1
}

# The folder of the portable Linux tools: sdk/tools/linux-x64, where Build-Extension.ps1 also
# keeps the .NET SDK and DepotDownloader.
# Globals:
#   FP_ROOT: the project folder.
# Outputs:
#   The absolute path of the folder, on standard output.
fp_tools_dir() {
    printf '%s\n' "$FP_ROOT/sdk/tools/linux-x64"
}

# Turns the GNU-style options Linux users expect into PowerShell parameters, into the array
# FP_ARGS: --ferrite-root and --FerriteRoot become -ferriteroot, --version=1.2.0 becomes
# -version 1.2.0, and a lone -- is dropped. PowerShell matches parameter names in any case.
# Globals:
#   FP_ARGS: set to the converted arguments.
# Arguments:
#   The arguments the launcher received.
fp_normalize_arguments() {
    FP_ARGS=()
    local argument name
    for argument in "$@"; do
        case "$argument" in
            --)
                ;;
            --[A-Za-z]*=*)
                name="${argument%%=*}"
                name="${name#--}"
                FP_ARGS+=("-${name//-/}" "${argument#*=}")
                ;;
            --[A-Za-z]*)
                name="${argument#--}"
                FP_ARGS+=("-${name//-/}")
                ;;
            *)
                FP_ARGS+=("$argument")
                ;;
        esac
    done
}

# Tells whether the arguments ask for the help: -h, -help, -? or /?, in any case.
# Arguments:
#   The arguments, already converted by fp_normalize_arguments.
# Returns:
#   0 when one of them asks for the help, 1 otherwise.
fp_wants_help() {
    local argument
    for argument in "$@"; do
        case "${argument,,}" in
            -h | -he | -hel | -help | '-?' | '/?')
                return 0
                ;;
        esac
    done
    return 1
}

# Shows the help of a script without preparing anything: no package is installed and nothing is
# downloaded. Any pwsh already there formats it; without one, the comment-based help is printed
# from the script.
# Globals:
#   FERRITE_PWSH: a pwsh to try first, when set.
# Arguments:
#   The path of the .ps1 script.
# Outputs:
#   The help, on standard output.
fp_show_help() {
    local script="$1" candidate
    for candidate in "${FERRITE_PWSH:-}" "$(command -v pwsh 2> /dev/null || true)" "$(fp_tools_dir)/pwsh/pwsh"; do
        if [ -n "$candidate" ] && [ -x "$candidate" ] &&
            "$candidate" -NoProfile -NonInteractive -File "$script" -Help 2> /dev/null; then
            return 0
        fi
    done
    awk '
        /^<#/ { inside = 1; next }
        /^#>/ { exit }
        !inside { next }
        /^\.PARAMETER / {
            if (!parameters) { print ""; print "PARAMETERS"; parameters = 1 }
            print "    -" $2
            describing = 1
            next
        }
        /^\.[A-Z]+$/ { describing = 0; print ""; print substr($0, 2); next }
        describing && length($0) > 0 { print "    " $0; next }
        { print }
    ' "$script"
}

# Checks that the system is one the scripts support: Linux, x86_64, with glibc.
# Returns:
#   0 when it is; otherwise exits with an error that says why not.
fp_check_system() {
    if [ "$(uname -s)" != Linux ]; then
        fp_fail 'This launcher is for Linux: on Windows, use the .ps1 script of the same name.'
    fi
    if [ "$(uname -m)" != x86_64 ]; then
        fp_fail "Only x86_64 Linux is supported, this system is $(uname -m)."
    fi
    local libc
    libc="$(ldd --version 2>&1 || true)"
    if [ -f /etc/alpine-release ] || [[ "${libc,,}" == *musl* ]]; then
        fp_fail 'musl-based systems (Alpine, ...) are not supported: DepotDownloader has no build for them.'
    fi
}

# Finds the package manager of the distribution, in this order: apt-get, dnf, yum, zypper,
# pacman.
# Outputs:
#   The name of the first one found, on standard output.
# Returns:
#   0 when one is found, 1 otherwise.
fp_package_manager() {
    local manager
    for manager in apt-get dnf yum zypper pacman; do
        if command -v "$manager" > /dev/null 2>&1; then
            printf '%s\n' "$manager"
            return 0
        fi
    done
    return 1
}

# Runs a command as root: directly when already root, otherwise through sudo, which may ask
# for the user's password.
# Arguments:
#   The command and its arguments.
# Returns:
#   The exit status of the command.
fp_as_root() {
    if [ "$(id -u)" -eq 0 ]; then
        "$@"
    else
        sudo "$@"
    fi
}

# Installs git with the package manager the system has, when it is missing: the package is
# called git in all of them.
# Returns:
#   0 when git is there; otherwise exits with an error that says what to do.
fp_install_git() {
    if command -v git > /dev/null 2>&1; then
        return 0
    fi

    local manager
    if ! manager="$(fp_package_manager)"; then
        fp_fail 'git is missing. No known package manager (apt-get, dnf, yum, zypper, pacman) to install it: install it by hand.'
    fi
    if [ "$(id -u)" -ne 0 ] && ! command -v sudo > /dev/null 2>&1; then
        fp_fail "git is missing. Run this script as root, or install sudo, so that $manager can install it."
    fi

    fp_info "git is missing. Installing it with $manager ..."
    case "$manager" in
        apt-get)
            # A fresh system or container has empty package lists.
            fp_as_root env DEBIAN_FRONTEND=noninteractive apt-get update -q || fp_fail 'apt-get update failed'
            fp_as_root env DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends git ca-certificates
            ;;
        dnf) fp_as_root dnf install -y git ;;
        yum) fp_as_root yum install -y git ;;
        zypper) fp_as_root zypper --non-interactive install git ;;
        pacman) fp_as_root pacman -S --needed --noconfirm git ;;
    esac || fp_fail "$manager could not install git"
}

# Downloads the engines, the git submodule, when a clone without --recursive left them out.
# Globals:
#   FP_ROOT: the project folder.
#   FP_ENGINES_RELATIVE: the folder of the submodule in it.
# Returns:
#   0 when the engines are there; otherwise exits with an error.
fp_ensure_engines() {
    if [ -f "$FP_ROOT/$FP_ENGINES_RELATIVE/linux/bootstrap.sh" ]; then
        return 0
    fi
    if ! git -C "$FP_ROOT" rev-parse --git-dir > /dev/null 2>&1; then
        fp_fail "$FP_ROOT is not a git clone: clone the repository with git clone --recursive."
    fi
    fp_info 'Downloading the engines (rust-ferrite-port) ...'
    git -C "$FP_ROOT" submodule update --init -- "$FP_ENGINES_RELATIVE" || fp_fail 'Could not download the engines.'
}

# Prepares the system for the .ps1 scripts: checks it, installs git, downloads the engines,
# then, with the engines' linux/bootstrap.sh, installs the system packages pwsh and .NET need
# and finds or downloads a pwsh on .NET 11.
# Globals:
#   FP_ROOT: the project folder.
#   FERRITE_ROOT: set to the folder of the engines, which bootstrap.sh expects.
#   FERRITE_PWSH: set to the path of pwsh, and exported.
# Returns:
#   0 when the system is ready; otherwise exits with an error that says what is missing.
fp_prepare() {
    fp_check_system
    fp_install_git
    fp_ensure_engines

    # The functions of the engines' own Linux launcher: system packages and pwsh on .NET 11.
    FERRITE_ROOT="$FP_ROOT/$FP_ENGINES_RELATIVE"
    # shellcheck source=/dev/null
    . "$FERRITE_ROOT/linux/bootstrap.sh"
    ferrite_install_requirements
    ferrite_check_icu
    ferrite_resolve_pwsh "$(fp_tools_dir)"
    export FERRITE_PWSH
}
