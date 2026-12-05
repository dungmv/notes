use std::{env, fs, io, path::PathBuf};

fn main() -> io::Result<()> {
    println!("cargo:rerun-if-env-changed=NOTES_OPENSSL_PDB_DIR");
    let Some(output) = env::var_os("NOTES_OPENSSL_PDB_DIR").map(PathBuf::from) else {
        return Ok(());
    };
    let Some(openssl_root) = env::var_os("DEP_OPENSSL_ROOT").map(PathBuf::from) else {
        return Ok(());
    };

    // openssl-src deletes the build tree referenced by /Zi and installs the PDB with its libs.
    // rustc bundles those libs into an rlib, so MSVC needs the PDB beside that rlib instead.
    let source = openssl_root.join("lib").join("ossl_static.pdb");
    if source.try_exists()? {
        let destination = output.join("ossl_static.pdb");
        println!("cargo:rerun-if-changed={}", source.display());
        println!("cargo:rerun-if-changed={}", destination.display());
        fs::create_dir_all(&output)?;
        fs::copy(source, destination)?;
    }
    Ok(())
}
